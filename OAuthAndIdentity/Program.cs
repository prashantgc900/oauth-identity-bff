using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using OAuthAndIdentity.Data;
using OAuthAndIdentity.Middlewares;
using OAuthAndIdentity.Models;
using OAuthAndIdentity.Options;
using OAuthAndIdentity.Services;
using System.Security.Claims;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddOptions<MicrosoftOidc>()
    .Bind(builder.Configuration.GetSection("Microsoft"))
    .Validate(option => !string.IsNullOrWhiteSpace(option.Authority), "Authority is required")
    .Validate(option => !string.IsNullOrWhiteSpace(option.ClientSecret), "ClientSecret is required")
    .Validate(option => !string.IsNullOrWhiteSpace(option.ClientId), "ClientId is required")
    .ValidateOnStart();

builder.Services.AddOptions<GoogleOidc>()
    .Bind(builder.Configuration.GetSection("Google"))
    .Validate(option => !string.IsNullOrWhiteSpace(option.Authority), "Authority is required")
    .Validate(option => !string.IsNullOrWhiteSpace(option.ClientSecret), "ClientSecret is required")
    .Validate(option => !string.IsNullOrWhiteSpace(option.ClientId), "ClientId is required")
    .ValidateOnStart();

builder.Services.AddOptions<SmtpOptions>()
    .Bind(builder.Configuration.GetSection("Smtp"))
    .Validate(option => !string.IsNullOrWhiteSpace(option.Email), "Email is required")
    .Validate(option => !string.IsNullOrWhiteSpace(option.Secrets), "Secrets is required")
    .Validate(option => !string.IsNullOrWhiteSpace(option.Host), "Host is required")
    .Validate(option => option.Port > 0, "Port is invalid")
    .ValidateOnStart();

builder.Services.AddOptions<RateLimitOptions>()
    .Bind(builder.Configuration.GetSection("RateLimit"))
    .Validate(option => option.PermitLimit > 0, "Invalid Permit Limit")
    .Validate(option => option.WindowSeconds > 0, "Invalid WindowSeconds")
    .ValidateOnStart();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ModifyRolePolicy", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Admin");
    });
});

var rateLimit = builder.Configuration.GetSection("RateLimit").Get<RateLimitOptions>() ?? throw new InvalidOperationException("RateLimit configuration is missing.");

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("fixed", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var path = httpContext.Request.Path.Value ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter($"{ip}:{path}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimit.PermitLimit,
                Window = TimeSpan.FromSeconds(rateLimit.WindowSeconds),
                QueueLimit = 0
            });
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Instance = context.HttpContext.Request.Path,
            Detail = "Too many requests. Please try again later.",
            Title = "Too Many Requests"
        };

        problemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

        await context.HttpContext.Response.WriteAsJsonAsync(problemDetails, options: null, contentType: "application/problem+json", token);
    };
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithOrigins(builder.Configuration["EndPoints:BaseUrl"] ?? "");
    });
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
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

builder.Services.AddAuthentication()
    .AddOpenIdConnect("Microsoft", options =>
    {
        var microsoftOidc = builder.Configuration.GetSection("Microsoft").Get<MicrosoftOidc>() ?? new MicrosoftOidc();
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
        var googleOidc = builder.Configuration.GetSection("Google").Get<GoogleOidc>() ?? new GoogleOidc();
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

builder.Services.ConfigureApplicationCookie(options =>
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

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

var app = builder.Build();

using (var scope = app.Services.CreateAsyncScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    string[] roles = { "Admin", "Manager", "User" };

    foreach(var role in roles)
    {
        if(!await roleManager.RoleExistsAsync(role))
        {
            var newRole = new IdentityRole
            {
                Name = role
            };

            var result = await roleManager.CreateAsync(newRole);

            if(!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to create role {role}");
            }
        }
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { };
