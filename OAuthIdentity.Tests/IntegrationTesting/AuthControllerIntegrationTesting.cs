using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using OAuthAndIdentity.Dtos.Request;
using OAuthAndIdentity.Dtos.Response;
using OAuthIdentity.Tests.Fakes;
using OAuthIdentity.Tests.Fixtures;
using OAuthIdentity.Tests.TestData;
using System.Net;
using System.Net.Http.Json;
using System.Web;

namespace OAuthIdentity.Tests.IntegrationTesting
{
    public class AuthControllerIntegrationTesting(CustomWebFactory factory) : IClassFixture<CustomWebFactory>
    {
        private readonly HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        
        [Fact]
        public async Task GetUserClaims_UnAuthorizedUser_Returns401UnAuthorized()
        {
            // Arrange

            // Act
            var response = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task RegisterUser_ValidRegisterRequest_Returns200()
        {
            // Arrange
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

            // Act
            var registerHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerHttpRequest, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var fakEmailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailModel = fakEmailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailModel.Subject);
            Assert.Contains("/confirm-email", emailModel.Body);
        }

        [Theory]
        [ClassData(typeof(InvalidRegisterRequestClass))]
        public async Task RegisterUser_InValidRegisterRequest_Returns400(RegisterUserRequest request)
        {
            // Arrange
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            // Act
            var registerRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerRequest, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task LoginUser_EmailNotConfirmed_Returns401()
        {
            // Arrange - RegisterUser
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerHttpRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            // Arrange - LoginUser
            var loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = password
                })
            };
            loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);

            var loginResponse = await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
            var responseBody = await loginResponse.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
            Assert.NotNull(responseBody);
            Assert.Equal("Invalid login credentials", responseBody.Detail);
        }

        [Fact]
        public async Task LoginUser_ValidLoginRequest_Returns200()
        {
            // Arrange - RegisterUser
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerHttpRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var confirmEmailQueryParams = HttpUtility.ParseQueryString(uri.Query);
            var confirmEmailUserId = confirmEmailQueryParams["userId"];
            var confirmEmailToken = confirmEmailQueryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={confirmEmailUserId}&token={confirmEmailToken}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange - LoginUser
            var loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = password
                })
            };
            loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var loginResponse = await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        }

        [Fact]
        public async Task LoginUser_ConfirmedUserInvalidPassword_Returns401()
        {
            // Arrange - RegisterUser
            var csrfTokenResponse = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfTokenResponse.StatusCode);
            var csrfToken = await csrfTokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfToken);
            Assert.False(string.IsNullOrWhiteSpace(csrfToken.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var response = await client.SendAsync(registerRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var confirmEmailQueryParams = HttpUtility.ParseQueryString(uri.Query);
            var confirmEmailUserId = confirmEmailQueryParams["userId"];
            var confirmEmailToken = confirmEmailQueryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={confirmEmailUserId}&token={confirmEmailToken}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange - LoginUser
            var loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = "NewPassword@123"
                })
            };
            loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var loginResponse = await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
            var problemDetails = await loginResponse.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
            Assert.NotNull(problemDetails);
            Assert.Equal("Invalid login credentials", problemDetails.Detail);
        }

        [Fact]
        public async Task LoginUser_ConfirmedUserInvalidPasswordMultipleAttempt_LocksUser()
        {
            // Arrange - RegisterUser
            var csrfTokenResponse = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfTokenResponse.StatusCode);
            var csrfToken = await csrfTokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfToken);
            Assert.False(string.IsNullOrWhiteSpace(csrfToken.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var response = await client.SendAsync(registerRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var confirmEmailQueryParams = HttpUtility.ParseQueryString(uri.Query);
            var confirmEmailUserId = confirmEmailQueryParams["userId"];
            var confirmEmailToken = confirmEmailQueryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={confirmEmailUserId}&token={confirmEmailToken}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange - LoginUser

            HttpRequestMessage? loginHttpRequest = null;
            for (int i = 0; i<5; i++)
            {
                loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
                {
                    Content = JsonContent.Create(new LoginUserRequest
                    {
                        Email = email,
                        Password = "NewPassword@123"
                    })
                };
                loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
                await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);
            }

            loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = password
                })
            };
            loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);

            var loginResponse = await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
            var problemDetails = await loginResponse.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
            Assert.NotNull(problemDetails);
            Assert.Equal("Invalid login credentials", problemDetails.Detail);
        }

        [Fact]
        public async Task GetUserClaims_ValidUser_Returns200WithUserClaims()
        {
            // Arrange - RegisterUser
            var csrfTokenResponse = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfTokenResponse.StatusCode);
            var csrfToken = await csrfTokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfToken);
            Assert.False(string.IsNullOrWhiteSpace(csrfToken.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var response = await client.SendAsync(registerRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var confirmEmailQueryParams = HttpUtility.ParseQueryString(uri.Query);
            var confirmEmailUserId = confirmEmailQueryParams["userId"];
            var confirmEmailToken = confirmEmailQueryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={confirmEmailUserId}&token={confirmEmailToken}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange - LoginUser
            var loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = password
                })
            };
            loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var loginResponse = await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);

            // Assert - LoginUser
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            // Arrange - UserClaims
            var userClaimsResponse = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

            // Assert - UserClaims
            Assert.Equal(HttpStatusCode.OK, userClaimsResponse.StatusCode);
        }

        [Fact]
        public async Task ForgotPassword_InvalidEmail_Returns200()
        {
            // Arrange
            var email = "test@gmail.com";
            var request = new ForgotPasswordRequest
            {
                Email = email
            };
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));


            // Act
            var forgotPasswordRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/forgot-password")
            {
                Content = JsonContent.Create(request)
            };
            forgotPasswordRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(forgotPasswordRequest, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var fakeEmailService = factory.Services.GetRequiredService<FakeEmailService>();
            Assert.DoesNotContain(fakeEmailService.Sent, e => e.Recipients.Contains(email) && e.Subject == "Reset Your Password");
        }

        [Fact]
        public async Task ForgotPassword_ValidEmail_Returns200()
        {
            // Arrange - RegisterUser
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var queryParams = HttpUtility.ParseQueryString(uri.Query);
            var userId = queryParams["userId"];
            var token = queryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={userId}&token={token}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange
            var forgotPasswordRequest = new ForgotPasswordRequest
            {
                Email = email
            };

            // Act
            var forgotPasswordHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/forgot-password")
            {
                Content = JsonContent.Create(forgotPasswordRequest)
            };
            forgotPasswordHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var forgotPasswordResponse = await client.SendAsync(forgotPasswordHttpRequest, TestContext.Current.CancellationToken);

            var fakeEmailService = factory.Services.GetRequiredService<FakeEmailService>();

            // Assert
            Assert.Equal(HttpStatusCode.OK, forgotPasswordResponse.StatusCode);
            Assert.Contains(fakeEmailService.Sent, e => e.Recipients.Contains(email) && e.Subject == "Reset Your Password" && e.Body.Contains("Click on following link to reset your password"));
        }

        [Fact]
        public async Task ResetPassword_ValidRequest_ResetsPassword()
        {
            // Arrange - RegisterUser
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerHttpRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var confirmEmailQueryParams = HttpUtility.ParseQueryString(uri.Query);
            var confirmEmailUserId = confirmEmailQueryParams["userId"];
            var confirmEmailToken = confirmEmailQueryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={confirmEmailUserId}&token={confirmEmailToken}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange - Forgot Password
            var forgotPasswordRequest = new ForgotPasswordRequest
            {
                Email = email
            };

            // Act - Forgot Password
            var forgotPasswordHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/forgot-password")
            {
                Content = JsonContent.Create(forgotPasswordRequest)
            };
            forgotPasswordHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var forgotPasswordResponse = await client.SendAsync(forgotPasswordHttpRequest, TestContext.Current.CancellationToken);

            var fakeEmailService = factory.Services.GetRequiredService<FakeEmailService>();

            // Assert - Forgot Password
            Assert.Equal(HttpStatusCode.OK, forgotPasswordResponse.StatusCode);
            Assert.Contains(fakeEmailService.Sent, e => e.Recipients.Contains(email) && e.Subject == "Reset Your Password" && e.Body.Contains("Click on following link to reset your password"));

            // Arrange - Reset Password
            var emailReceived = fakeEmailService.Sent.Last(e => e.Recipients.Contains(email) && e.Subject == "Reset Your Password");
            var urlIndex = emailReceived.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlIndex > 0);
            var resetPasswordGetUrl = new Uri(emailReceived.Body[urlIndex..].Trim());
            var queryParams = HttpUtility.ParseQueryString(resetPasswordGetUrl.Query);

            var userId = queryParams["userId"];
            var token = queryParams["token"];

            Assert.False(string.IsNullOrWhiteSpace(userId));
            Assert.False(string.IsNullOrWhiteSpace(token));

            var newPassword = "NewPassword@12345";

            var resetPasswordRequest = new ResetPasswordRequest
            {
                UserId = userId,
                Token = token,
                Password = newPassword
            };

            // Act - Reset Password
            var resetPasswordHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/reset-password")
            {
                Content = JsonContent.Create(resetPasswordRequest)
            };
            resetPasswordHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var resetResponse = await client.SendAsync(resetPasswordHttpRequest, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);

            var validLoginRequest = new LoginUserRequest
            {
                Email = email,
                Password = newPassword
            };

            var validLoginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(validLoginRequest)
            };
            validLoginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var validLoginResponse = await client.SendAsync(validLoginHttpRequest, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, validLoginResponse.StatusCode);

            var inValidLoginRequest = new LoginUserRequest
            {
                Email = email,
                Password = password
            };

            csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);

            var invalidLoginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(inValidLoginRequest)
            };
            invalidLoginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var inValidLoginResponse = await client.SendAsync(invalidLoginHttpRequest, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, inValidLoginResponse.StatusCode);
        }

        [Fact]
        public async Task GetUserClaims_AfterPasswordReset_Returns401()
        {
            // Arrange - RegisterUser
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            var newClient = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

            // Act - RegisterUser
            var registerHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerHttpRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var confirmEmailQueryParams = HttpUtility.ParseQueryString(uri.Query);
            var confirmEmailUserId = confirmEmailQueryParams["userId"];
            var confirmEmailToken = confirmEmailQueryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={confirmEmailUserId}&token={confirmEmailToken}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange - LoginUser
            var loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = password
                })
            };
            loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var loginResponse = await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);

            // Assert - LoginUser
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var csrfToken1 = await newClient.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            var csrfTokenResponse1 = await csrfToken1.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse1);

            var newLoginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = password
                })
            };
            newLoginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse1.Token);
            var newLoginResponse = await newClient.SendAsync(newLoginHttpRequest, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, newLoginResponse.StatusCode);

            var userClaimsResponse = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, userClaimsResponse.StatusCode);

            var userClaimsResponseFromNewClient = await newClient.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, userClaimsResponseFromNewClient.StatusCode);

            // Arrange - Forgot Password
            var forgotPasswordRequest = new ForgotPasswordRequest
            {
                Email = email
            };

            // Act - Forgot Password
            csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);

            var forgotPasswordHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/forgot-password")
            {
                Content = JsonContent.Create(forgotPasswordRequest)
            };
            forgotPasswordHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var forgotPasswordResponse = await client.SendAsync(forgotPasswordHttpRequest, TestContext.Current.CancellationToken);

            var fakeEmailService = factory.Services.GetRequiredService<FakeEmailService>();

            // Assert - Forgot Password
            Assert.Equal(HttpStatusCode.OK, forgotPasswordResponse.StatusCode);
            Assert.Contains(fakeEmailService.Sent, e => e.Recipients.Contains(email) && e.Subject == "Reset Your Password" && e.Body.Contains("Click on following link to reset your password"));

            // Arrange - Reset Password
            var emailReceived = fakeEmailService.Sent.Last(e => e.Recipients.Contains(email) && e.Subject == "Reset Your Password");
            var urlIndex = emailReceived.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlIndex > 0);
            var resetPasswordGetUrl = new Uri(emailReceived.Body[urlIndex..].Trim());
            var queryParams = HttpUtility.ParseQueryString(resetPasswordGetUrl.Query);

            var userId = queryParams["userId"];
            var token = queryParams["token"];

            Assert.False(string.IsNullOrWhiteSpace(userId));
            Assert.False(string.IsNullOrWhiteSpace(token));

            var newPassword = "NewPassword@12345";

            var resetPasswordRequest = new ResetPasswordRequest
            {
                UserId = userId,
                Token = token,
                Password = newPassword
            };

            // Act - Reset Password
            var resetPasswordHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/reset-password")
            {
                Content = JsonContent.Create(resetPasswordRequest)
            };
            resetPasswordHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var resetResponse = await client.SendAsync(resetPasswordHttpRequest, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);

            var claimsResponse = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, claimsResponse.StatusCode);

            var claimsResponseFromNewClient = await newClient.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, claimsResponseFromNewClient.StatusCode);
        }

        [Fact]
        public async Task LogOut_ValidSession_LogsOutAndReturns200AndMeReturns401()
        {
            // Arrange - RegisterUser
            var csrfTokenResponse = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfTokenResponse.StatusCode);
            var csrfToken = await csrfTokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfToken);
            Assert.False(string.IsNullOrWhiteSpace(csrfToken.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var response = await client.SendAsync(registerHttpRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var confirmEmailQueryParams = HttpUtility.ParseQueryString(uri.Query);
            var confirmEmailUserId = confirmEmailQueryParams["userId"];
            var confirmEmailToken = confirmEmailQueryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={confirmEmailUserId}&token={confirmEmailToken}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange - LoginUser
            var loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = password
                })
            };
            loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var loginResponse = await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            // Act - Logout
            csrfTokenResponse = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            csrfToken = await csrfTokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfToken);
            var logOutRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
            logOutRequest.Headers.Add("X-CSRF-TOKEN", csrfToken.Token);
            var logOutResponse = await client.SendAsync(logOutRequest, TestContext.Current.CancellationToken);

            // Assert - Logout
            Assert.Equal(HttpStatusCode.OK, logOutResponse.StatusCode);

            var userClaimResponse = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, userClaimResponse.StatusCode);
        }

        [Fact]
        public async Task LogOut_UnauthorizedUser_Returns401()
        {
            // Act
            var response = await client.PostAsync("/api/auth/logout", null, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task LogOut_ValidSession_Returns400WithoutCsrfToken()
        {
            // Arrange - RegisterUser
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var password = "Test@12345;";

            var request = new RegisterUserRequest
            {
                FirstName = "Test",
                LastName = "Test",
                Email = email,
                Password = password
            };

            // Act - RegisterUser
            var registerHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(request)
            };
            registerHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var response = await client.SendAsync(registerHttpRequest, TestContext.Current.CancellationToken);

            // Assert - RegisterUser
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var emailService = factory.Services.GetRequiredService<FakeEmailService>();
            var emailResponse = emailService.Sent.Last(e => e.Recipients.Contains(email));
            Assert.Equal("Confirm your email", emailResponse.Subject);
            Assert.Contains("/confirm-email", emailResponse.Body);

            // Arrange - Confirm Email
            var urlStart = emailResponse.Body.IndexOf("https://", StringComparison.Ordinal);
            Assert.True(urlStart >= 0);
            var uri = new Uri(emailResponse.Body[urlStart..].Trim());
            var confirmEmailQueryParams = HttpUtility.ParseQueryString(uri.Query);
            var confirmEmailUserId = confirmEmailQueryParams["userId"];
            var confirmEmailToken = confirmEmailQueryParams["token"];

            // Act - Confirm Email
            var confirmEmailResponse = await client.GetAsync($"/api/auth/confirm-email?userId={confirmEmailUserId}&token={confirmEmailToken}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, confirmEmailResponse.StatusCode);

            // Arrange - LoginUser
            var loginHttpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginUserRequest
                {
                    Email = email,
                    Password = password
                })
            };
            loginHttpRequest.Headers.Add("X-CSRF-TOKEN", csrfTokenResponse.Token);
            var loginResponse = await client.SendAsync(loginHttpRequest, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            // Act - Logout
            var logOutResponse = await client.PostAsync("/api/auth/logout", null, TestContext.Current.CancellationToken);

            // Assert - Logout
            Assert.Equal(HttpStatusCode.BadRequest, logOutResponse.StatusCode);
        }
    }
}
