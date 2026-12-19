using Microsoft.AspNetCore.Mvc;
using OAuthAndIdentity.Options;
using System.Threading.RateLimiting;

namespace OAuthAndIdentity.Extensions
{
    public static class RateLimitingExtensions
    {
        public static IServiceCollection AddRateLimiting(this IServiceCollection services, IConfiguration configuration)
        {
            var rateLimit = configuration.GetSection("RateLimit").Get<RateLimitOptions>() ?? throw new InvalidOperationException("RateLimit configuration is missing.");
            services.AddRateLimiter(options =>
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

            return services;
        }
    }
}
