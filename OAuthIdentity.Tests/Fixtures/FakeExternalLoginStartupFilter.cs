using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace OAuthIdentity.Tests.Fixtures
{
    internal class FakeExternalLoginStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (context, nextMiddleware) =>
                {
                    var path = context.Request.Path.Value ?? "";
                    string? provider = path switch
                    {
                        "/signin-google" => "Google",
                        "/signin-microsoft" => "Microsoft",
                        _ => null
                    };

                    if (provider is null)
                    {
                        await nextMiddleware();
                        return;
                    }

                    var email = context.Request.Query["email"].FirstOrDefault() ?? "";
                    var providerKey = context.Request.Query["sub"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");

                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Email, email),
                        new Claim(ClaimTypes.NameIdentifier, providerKey),
                        new Claim(ClaimTypes.GivenName, "OAuth"),
                        new Claim(ClaimTypes.Surname, "User"),
                    };

                    var identity = new ClaimsIdentity(claims, IdentityConstants.ExternalScheme);

                    var principal = new ClaimsPrincipal(identity);
                    var properties = new AuthenticationProperties();
                    properties.Items["LoginProvider"] = provider;

                    await context.SignInAsync(IdentityConstants.ExternalScheme, principal, properties);

                    context.Response.Redirect("/api/auth/external-callback");
                });

                next(app);
            };
        }
    }
}
