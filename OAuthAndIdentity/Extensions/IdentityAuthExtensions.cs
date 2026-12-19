using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using OAuthAndIdentity.Data;
using OAuthAndIdentity.Models;
using OAuthAndIdentity.Options;
using System.Security.Claims;

namespace OAuthAndIdentity.Extensions
{
    public static class IdentityAuthExtensions
    {
        public static IServiceCollection AddIdentityAuth(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"));
            });

            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireDigit = true;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);

                options.SignIn.RequireConfirmedEmail = true;
                options.SignIn.RequireConfirmedPhoneNumber = false;
            })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            services.AddAuthentication()
                .AddOpenIdConnect("Microsoft", options =>
                {
                    var microsoftOidc = configuration.GetSection("Microsoft").Get<MicrosoftOidc>() ?? new MicrosoftOidc();
                    options.Authority = microsoftOidc.Authority;
                    options.ClientId = microsoftOidc.ClientId;
                    options.ClientSecret = microsoftOidc.ClientSecret;
                    options.UsePkce = true;
                    options.ResponseType = OpenIdConnectResponseType.Code;
                    options.CallbackPath = "/signin-microsoft";
                    options.SignInScheme = IdentityConstants.ExternalScheme;

                    options.Scope.Clear();
                    options.Scope.Add("openid");
                    options.Scope.Add("profile");
                    options.Scope.Add("email");

                    options.SaveTokens = false;
                    options.MapInboundClaims = false;
                    options.GetClaimsFromUserInfoEndpoint = true;

                    options.TokenValidationParameters.NameClaimType = "name";
                    options.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "sub");
                    options.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
                })
                .AddOpenIdConnect("Google", options =>
                {
                    var googleOidc = configuration.GetSection("Google").Get<GoogleOidc>() ?? new GoogleOidc();
                    options.Authority = googleOidc.Authority;
                    options.ClientId = googleOidc.ClientId;
                    options.ClientSecret = googleOidc.ClientSecret;
                    options.CallbackPath = "/signin-google";
                    options.UsePkce = true;
                    options.SignInScheme = IdentityConstants.ExternalScheme;
                    options.ResponseType = OpenIdConnectResponseType.Code;

                    options.Scope.Clear();
                    options.Scope.Add("openid");
                    options.Scope.Add("profile");
                    options.Scope.Add("email");

                    options.MapInboundClaims = false;
                    options.GetClaimsFromUserInfoEndpoint = true;
                    options.SaveTokens = false;

                    options.TokenValidationParameters.NameClaimType = "name";
                    options.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "sub");
                    options.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
                });

            services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "__Host-Bff.Session";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.HttpOnly = true;
                options.Cookie.Path = "/";

                options.ExpireTimeSpan = TimeSpan.FromHours(2);
                options.SlidingExpiration = true;

                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = 401;
                    return Task.CompletedTask;
                };

                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = 403;
                    return Task.CompletedTask;
                };
            });

            services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-CSRF-TOKEN";

                options.Cookie.Path = "/";
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.Name = "__Host-Identity.Csrf";
            });

            services.AddAuthorization(options =>
            {
                options.AddPolicy("ModifyRolePolicy", policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireRole("Admin");
                });
            });

            services.Configure<SecurityStampValidatorOptions>(options =>
            {
                options.ValidationInterval = TimeSpan.Zero;
            });

            return services;
        }
    }
}
