using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using OAuthAndIdentity.Dtos.Request;
using OAuthAndIdentity.Dtos.Response;
using OAuthIdentity.Tests.Fakes;
using OAuthIdentity.Tests.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Web;
using static Microsoft.ApplicationInsights.MetricDimensionNames.TelemetryContext;

namespace OAuthIdentity.Tests.IntegrationTesting
{
    public class UsersControllerIntegrationTesting(CustomWebFactory factory) : IClassFixture<CustomWebFactory>
    {
        private readonly HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        [Fact]
        public async Task GetUsersWithRole_AnonymousRequest_Returns401()
        {
            // Act
            var response = await client.GetAsync("/api/users/roles/admin", TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsersWithRole_AdminRole_Returns200()
        {
            // Arrange
            var authenticatedClient = CreateAuthenticatedClient(new List<Claim>
            {
                new Claim(ClaimTypes.Email, "admin@gmail.com"),
                new Claim(ClaimTypes.Role, "Admin")
            });

            // Act
            var response = await authenticatedClient.GetAsync("/api/users/roles/admin", TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Theory]
        [InlineData("manager@gmail.com", "Manager")]
        [InlineData("user@gmail.com", "User")]
        public async Task GetUsersWithRole_UnAuthorizedRole_Returns403(string email, string role)
        {
            // Arrange
            var authenticatedClient = CreateAuthenticatedClient(new List<Claim>
            {
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role)
            });

            // Act
            var response = await authenticatedClient.GetAsync("/api/users/roles/admin", TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task AddRoleToUser_AnonymousRequest_Returns401()
        {
            // Arrange
            var addRoleRequest = new AddRoleRequest
            {
                Roles = ["Admin"]
            };

            // Act
            var response = await client.PostAsJsonAsync("/api/users/12345/roles", addRoleRequest, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Theory]
        [InlineData("user@gmail.com", "User")]
        [InlineData("manager@gmail.com", "Manager")]
        public async Task AddRoleToUser_UnAuthorizedRole_Returns403(string email, string role)
        {
            // Arrange
            var authenticatedClient = CreateAuthenticatedClient(new List<Claim>
            {
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role)
            });

            var addRoleRequest = new AddRoleRequest
            {
                Roles = ["Admin"]
            };

            // Act
            var response = await authenticatedClient.PostAsJsonAsync("/api/users/12345/roles", addRoleRequest, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task AddRoleToUser_AuthorizedRoleInvalidUserIdRequest_Returns404()
        {
            // Arrange
            var authenticatedClient = CreateAuthenticatedClient(new List<Claim>
            {
                new Claim(ClaimTypes.Email, "admin@gmail.com"),
                new Claim(ClaimTypes.Role, "Admin")
            });

            var addRoleRequest = new AddRoleRequest
            {
                Roles = ["Manager"]
            };

            var csrfTokenResponse = await authenticatedClient.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfTokenResponse.StatusCode);
            var csrfToken = await csrfTokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfToken);
            Assert.False(string.IsNullOrWhiteSpace(csrfToken.Token));

            var addRoleMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/users/randomemail/roles")
            {
                Content = JsonContent.Create(addRoleRequest)
            };
            addRoleMessage.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);

            // Act
            var response = await authenticatedClient.SendAsync(addRoleMessage, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
            Assert.NotNull(problemDetails);
            Assert.Equal("User not found", problemDetails.Detail);
        }

        [Fact]
        public async Task AddRoleToUser_AuthorizedRoleAddingInvalidRole_Returns404()
        {
            // Arrange - Register User
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            var email = $"{Guid.NewGuid():N}@test.com";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = "Test@12345;"
            };

            // Act - Register User
            var registerRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerRequest, TestContext.Current.CancellationToken);

            // Assert - Register User
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email) && e.Subject == "Confirm your email");

            var urlIndex = emailResponse.Body.IndexOf("https://");
            Assert.True(urlIndex >= 0);
            var confirmEmailUrl = new Uri(emailResponse.Body[urlIndex..].Trim());

            var queryParams = HttpUtility.ParseQueryString(confirmEmailUrl.Query);
            var userId = queryParams["userId"];
            Assert.False(string.IsNullOrWhiteSpace(userId));

            // Arrange
            var authenticatedClient = CreateAuthenticatedClient(new List<Claim>
            {
                new Claim(ClaimTypes.Email, "admin@gmail.com"),
                new Claim(ClaimTypes.Role, "Admin")
            });

            var addRoleRequest = new AddRoleRequest
            {
                Roles = ["InvalidRole"]
            };

            csrfToken = await authenticatedClient.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);

            var addRoleMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/users/{userId}/roles")
            {
                Content = JsonContent.Create(addRoleRequest)
            };
            addRoleMessage.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);

            // Act
            var addRoleResponse = await authenticatedClient.SendAsync(addRoleMessage, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, addRoleResponse.StatusCode);
            var problemDetails = await addRoleResponse.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
            Assert.NotNull(problemDetails);
            Assert.Equal("Role not found", problemDetails.Detail);
        }

        [Fact]
        public async Task AddRoleToUser_AuthorizedRoleAddingValidRoleToValidUser_Returns200()
        {
            // Arrange - Register User
            var csrfTokenResponse = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfTokenResponse.StatusCode);
            var csrfToken = await csrfTokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfToken);
            Assert.False(string.IsNullOrWhiteSpace(csrfToken.Token));

            var email = $"{Guid.NewGuid():N}@test.com";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = "Test@12345;"
            };

            // Act - Register User
            var registerRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var response = await client.SendAsync(registerRequest, TestContext.Current.CancellationToken);

            // Assert - Register User
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email) && e.Subject == "Confirm your email");

            var urlIndex = emailResponse.Body.IndexOf("https://");
            Assert.True(urlIndex >= 0);
            var confirmEmailUrl = new Uri(emailResponse.Body[urlIndex..].Trim());

            var queryParams = HttpUtility.ParseQueryString(confirmEmailUrl.Query);
            var userId = queryParams["userId"];
            Assert.False(string.IsNullOrWhiteSpace(userId));

            // Arrange
            var authenticatedClient = CreateAuthenticatedClient(new List<Claim>
            {
                new Claim(ClaimTypes.Email, "admin@gmail.com"),
                new Claim(ClaimTypes.Role, "Admin")
            });

            var addRoleRequest = new AddRoleRequest
            {
                Roles = ["Manager"]
            };

            csrfTokenResponse = await authenticatedClient.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            csrfToken = await csrfTokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfToken);

            var addRoleMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/users/{userId}/roles")
            {
                Content = JsonContent.Create(addRoleRequest)
            };
            addRoleMessage.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);

            // Act
            var addRoleResponse = await authenticatedClient.SendAsync(addRoleMessage, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.OK, addRoleResponse.StatusCode);

            var getUsersRoleResponse = await authenticatedClient.GetAsync("/api/users/roles/Manager", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, getUsersRoleResponse.StatusCode);
            var userResponses = await getUsersRoleResponse.Content.ReadFromJsonAsync<List<UserDetailsResponse>>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(userResponses);
            Assert.True(userResponses.Count > 0);
            Assert.Contains(userResponses, response => response.Email == email && response.UserId == userId);
        }

        [Fact]
        public async Task AddRoleToUser_AuthorizedRoleWithoutCsrfToken_Returns400()
        {
            // Arrange
            var authenticatedClient = CreateAuthenticatedClient(new List<Claim>
            {
                new Claim(ClaimTypes.Email, "admin@gmail.com"),
                new Claim(ClaimTypes.Role, "Admin")
            });

            var addRoleRequest = new AddRoleRequest
            {
                Roles = ["Manager"]
            };

            // Act
            var addRoleResponse = await authenticatedClient.PostAsJsonAsync($"/api/users/randomId/roles", addRoleRequest, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, addRoleResponse.StatusCode);
        }

        private HttpClient CreateAuthenticatedClient(IList<Claim> claims)
        {
            TestAuthHandler.Claims = claims;
            return factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthHandler.Scheme;
                        options.DefaultChallengeScheme = TestAuthHandler.Scheme;
                        options.DefaultScheme = TestAuthHandler.Scheme;
                    }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.Scheme, options => { });
                });
            }).CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
        }
    }
}
