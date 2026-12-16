using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using OAuthIdentity.Tests.Fixtures;
using System.Net;
using System.Net.Http.Json;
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
        }

        private HttpClient CreateOauthClient()
        {
            return factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    ConfigureFakeProvider(services, "Microsoft");
                    ConfigureFakeProvider(services, "Google");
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
