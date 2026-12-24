using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using OAuthAndIdentity.Dtos.Request;
using OAuthAndIdentity.Dtos.Response;
using OAuthIdentity.Tests.Fakes;
using OAuthIdentity.Tests.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Web;

namespace OAuthIdentity.Tests.IntegrationTesting
{
    public class OAuthIntegrationTesting(CustomWebFactory factory) : IClassFixture<CustomWebFactory>
    {
        private readonly HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        [Fact]
        public async Task ExternalCallBack_NonOauthClient_Returns401()
        {
            // Act
            var response = await client.GetAsync("/api/auth/external-callback", TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(problemDetails);
            Assert.Equal("External login information is missing", problemDetails.Detail);
        }

        [Theory]
        [InlineData("google")]
        [InlineData("microsoft")]
        public async Task OAuthLogin_ShouldRedirectToProvider(string provider)
        {
            // Arrange
            var oauthClient = CreateOauthClient();

            // Act
            var response = await oauthClient.GetAsync($"/api/auth/login/{provider}", TestContext.Current.CancellationToken);

            // Response format from above is:
            //HTTP / 1.1 302 Found
            //Location: https://google.test/authorize?
            //client_id = test-client
            //& response_type = code
            //& state = xyz
            //& nonce = abc
            //& code_challenge = 123
            
            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            var location = response.Headers.Location;
            Assert.NotNull(location);
            Assert.Equal($"{provider}.test", location.Host);

            var query = HttpUtility.ParseQueryString(location.Query);
            Assert.Equal("test-client", query["client_id"]);
            Assert.Equal("code", query["response_type"]);
            Assert.False(string.IsNullOrWhiteSpace(query["code_challenge"]));
            Assert.False(string.IsNullOrEmpty(query["state"]));
            Assert.False(string.IsNullOrEmpty(query["nonce"]));
            Assert.Contains($"/signin-{provider}", query["redirect_uri"]);
            Assert.Equal("S256", query["code_challenge_method"]);
            Assert.Equal("https", location.Scheme);
            Assert.Equal("/authorize", location.AbsolutePath);
        }

        [Theory]
        [InlineData("google")]
        [InlineData("microsoft")]
        public async Task ExternalCallBack_ValidUser_ShouldSignIn(string provider)
        {
            // Arrange
            var oauthClient = CreateOauthClient();
            var email = $"{provider}-{Guid.NewGuid():N}@oauth.test";
            var sub = $"{provider}-sub-{Guid.NewGuid():N}";
            var oauthClientResponse = await oauthClient.GetAsync($"/signin-{provider}?email={Uri.EscapeDataString(email)}&sub={Uri.EscapeDataString(sub)}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, oauthClientResponse.StatusCode);
            Assert.NotNull(oauthClientResponse.Headers.Location);
            Assert.Contains("/api/auth/external-callback", oauthClientResponse.Headers.Location.OriginalString);

            // Act & Assert
            var callBackResponse = await oauthClient.GetAsync(oauthClientResponse.Headers.Location, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, callBackResponse.StatusCode);
            Assert.NotNull(callBackResponse.Headers.Location);

            var meResponse = await oauthClient.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
            var body = await meResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(body.GetProperty("isAuthenticated").GetBoolean());
        }

        [Fact]
        public async Task ExternalCallBack_AlreadyExistingEmail_ReturnsConflict()
        {
            // Arrange - RegisterUser
            var csrfToken = await client.GetAsync("/api/auth/csrf-token", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, csrfToken.StatusCode);
            var csrfTokenResponse = await csrfToken.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(csrfTokenResponse);
            Assert.False(string.IsNullOrWhiteSpace(csrfTokenResponse.Token));

            var email = $"{Guid.NewGuid():N}@test.com";
            var sub = $"google-sub-{Guid.NewGuid():N}";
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

            // Arrange - ExternalCallBack
            var oauthClient = CreateOauthClient();
            var oauthClientResponse = await oauthClient.GetAsync($"/signin-google?email={Uri.EscapeDataString(email)}&sub={Uri.EscapeDataString(sub)}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, oauthClientResponse.StatusCode);
            Assert.NotNull(oauthClientResponse.Headers.Location);
            Assert.Contains("/api/auth/external-callback", oauthClientResponse.Headers.Location.OriginalString);

            // Act & Assert
            var callBackResponse = await oauthClient.GetAsync(oauthClientResponse.Headers.Location, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Conflict, callBackResponse.StatusCode);
            var problemDetails = await callBackResponse.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(problemDetails);
            Assert.Equal("An account with email already exists", problemDetails.Detail);

            var meResponse = await oauthClient.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);
        }

        [Theory]
        [InlineData("google")]
        [InlineData("microsoft")]
        public async Task ExternalCallBack_ValidUserLoginTwice_ShouldSignIn(string provider)
        {
            // Arrange
            var oauthClient = CreateOauthClient();
            var email = $"{provider}-{Guid.NewGuid():N}@oauth.test";
            var sub = $"{provider}-sub-{Guid.NewGuid():N}";
            var oauthClientResponse = await oauthClient.GetAsync($"/signin-{provider}?email={Uri.EscapeDataString(email)}&sub={Uri.EscapeDataString(sub)}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, oauthClientResponse.StatusCode);
            Assert.NotNull(oauthClientResponse.Headers.Location);
            Assert.Contains("/api/auth/external-callback", oauthClientResponse.Headers.Location.OriginalString);

            // Act & Assert
            var callBackResponse = await oauthClient.GetAsync(oauthClientResponse.Headers.Location, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, callBackResponse.StatusCode);
            Assert.NotNull(callBackResponse.Headers.Location);

            var loginClient = CreateOauthClient();
            var oauthClientResponse2 = await loginClient.GetAsync($"/signin-{provider}?email={Uri.EscapeDataString(email)}&sub={Uri.EscapeDataString(sub)}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, oauthClientResponse2.StatusCode);
            Assert.NotNull(oauthClientResponse2.Headers.Location);
            Assert.Contains("/api/auth/external-callback", oauthClientResponse2.Headers.Location.OriginalString);

            // Act & Assert
            var callBackResponse2 = await loginClient.GetAsync(oauthClientResponse2.Headers.Location, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, callBackResponse2.StatusCode);
            Assert.NotNull(callBackResponse2.Headers.Location);

            var meResponse2 = await loginClient.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, meResponse2.StatusCode);
            var body2 = await meResponse2.Content.ReadFromJsonAsync<UserClaimsResponse>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(body2);
            Assert.True(body2.IsAuthenticated);
        }

        [Fact]
        public async Task ExternalCallBack_MissingEmail_ReturnsBadRequest()
        {
            // Arrange
            var email = "";
            var sub = $"google-sub-{Guid.NewGuid():N}";

            var oauthClient = CreateOauthClient();
            var oauthClientResponse = await oauthClient.GetAsync($"/signin-google?email={Uri.EscapeDataString(email)}&sub={Uri.EscapeDataString(sub)}", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, oauthClientResponse.StatusCode);
            Assert.NotNull(oauthClientResponse.Headers.Location);
            Assert.Contains("/api/auth/external-callback", oauthClientResponse.Headers.Location.OriginalString);

            // Act & Assert
            var callBackResponse = await oauthClient.GetAsync(oauthClientResponse.Headers.Location, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.BadRequest, callBackResponse.StatusCode);
            var problemDetails = await callBackResponse.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken: TestContext.Current.CancellationToken);
            Assert.NotNull(problemDetails);
            Assert.Equal("Email is required", problemDetails.Detail);

            var meResponse = await oauthClient.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);
        }

        private HttpClient CreateOauthClient()
        {
            return factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    ConfigureFakeProvider(services, "Microsoft");
                    ConfigureFakeProvider(services, "Google");

                    services.AddTransient<IStartupFilter, FakeExternalLoginStartupFilter>();
                });
            })
                .CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost"),
                    HandleCookies = true
                });
        }

        private static void ConfigureFakeProvider(IServiceCollection services, string provider)
        {
            services.PostConfigure<OpenIdConnectOptions>(provider, options =>
            {
                var issuer = $"https://{provider.ToLowerInvariant()}.test";

                var configuration = new OpenIdConnectConfiguration
                {
                    Issuer = issuer,
                    AuthorizationEndpoint = $"{issuer}/authorize",
                    TokenEndpoint = $"{issuer}/token",
                    UserInfoEndpoint = $"{issuer}/userinfo"
                };

                options.ClientId = "test-client";
                options.ClientSecret = "test-secret";
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            });
        }
    }
}
