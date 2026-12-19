using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OAuthAndIdentity.Exceptions;

namespace OAuthAndIdentity.Middlewares
{
    public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var statusCode = exception switch
            {
                UserLoginException => 401,
                RegisterUserException => 400,
                ConfirmEmailException => 400,
                ExternalCallBackUnauthorizedException => 401,
                ConflictException => 409,
                BadHttpRequestException => 400,
                ExternalCallBackBadRequestException => 400,
                NotFoundException => 404,
                AntiforgeryValidationException => 400,
                _ => 500
            };

            if (statusCode >= 500)
            {
                logger.LogError(exception, "Unhandled Exception Occured.");
            }

            if (statusCode < 500)
            {
                logger.LogWarning(exception, "Request failed with statusCode {StatusCode}", statusCode);
            }

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Instance = httpContext.Request.Path,
                Detail = statusCode == 500 ? "An unexpected error occured" : exception.Message,
                Title = statusCode switch
                {
                    400 => "Bad Request",
                    401 => "Unauthorized",
                    403 => "Forbidden",
                    404 => "Not Found",
                    409 => "Conflict",
                    _ => "Internal Server Error"
                }
            };

            problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;
            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response.WriteAsJsonAsync(problemDetails,
                options: null,
                contentType: "application/problem+json",
                cancellationToken);

            return true;
        }
    }
}
