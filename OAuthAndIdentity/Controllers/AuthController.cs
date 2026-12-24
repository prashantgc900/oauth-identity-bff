using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OAuthAndIdentity.Dtos.Request;
using OAuthAndIdentity.Dtos.Response;
using OAuthAndIdentity.Models;
using OAuthAndIdentity.Services;

namespace OAuthAndIdentity.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AuthController(IAuthService authService, 
        SignInManager<ApplicationUser> signInManager,
        IAntiforgery antiforgery) : ControllerBase
    {
        [HttpGet("me")]
        public async Task<IActionResult> GetUserClaims()
        {
            var userClaimsInfo = new UserClaimsResponse
            {
                IsAuthenticated = User.Identity?.IsAuthenticated,
                Name = User.Identity?.Name,
                Claims = [.. User.Claims.Select(c => new ClaimResponse
                {
                    Type = c.Type,
                    Value = c.Value
                })]
            };

            return Ok(userClaimsInfo);
        }

        [AllowAnonymous]
        [HttpGet("login/google")]
        public async Task<IActionResult> LoginToGoogle()
        {
            var redirectUrl = Url.Action(nameof(ExternalCallBack), "Auth");
            var properties = signInManager.ConfigureExternalAuthenticationProperties("Google", redirectUrl);

            return Challenge(properties, "Google");
        }

        [AllowAnonymous]
        [HttpGet("login/microsoft")]
        public async Task<IActionResult> LoginToMicrosoft()
        {
            var redirectUrl = Url.Action(nameof(ExternalCallBack), "Auth");
            var properties = signInManager.ConfigureExternalAuthenticationProperties("Microsoft", redirectUrl);

            return Challenge(properties, "Microsoft");
        }

        [AllowAnonymous]
        [HttpGet("external-callback")]
        [EnableRateLimiting("fixed")]
        public async Task<IActionResult> ExternalCallBack()
        {
            try
            {
                await authService.ExternalCallBack(HttpContext.RequestAborted);
                return Redirect("/dashboard");
            }
            finally
            {
                await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            }
        }

        [Authorize]
        [HttpPost("logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogOut()
        {
            await authService.LogOut();
            
            return Ok(new MessageResponse
            {
                Message = "Logout successfull"
            });
        }

        [AllowAnonymous]
        [HttpPost("register")]
        [EnableRateLimiting("fixed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterUser([FromBody] RegisterUserRequest registerUserRequest)
        {
            await authService.RegisterUser(registerUserRequest, HttpContext.RequestAborted);
            return Ok(new MessageResponse
            {
                Message = "Check your email to confirm email address"
            });
        }

        [AllowAnonymous]
        [HttpGet("confirm-email")]
        [EnableRateLimiting("fixed")]
        public async Task<IActionResult> ConfirmEmail([FromQuery] ConfirmEmailRequest confirmEmailRequest)
        {
            await authService.ConfirmEmail(confirmEmailRequest, HttpContext.RequestAborted);
            return Ok(new MessageResponse
            {
                Message = "Email Confirmed Successfully"
            });
        }

        [AllowAnonymous]
        [HttpPost("login")]
        [EnableRateLimiting("fixed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginUser([FromBody] LoginUserRequest loginUserRequest)
        {
            await authService.LoginUser(loginUserRequest, HttpContext.RequestAborted);

            return Ok(new MessageResponse
            {
                Message = "User Logged In Successfully"
            });
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        [EnableRateLimiting("fixed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest forgotPasswordRequest)
        {
            await authService.ForgotPassword(forgotPasswordRequest, HttpContext.RequestAborted);

            return Ok(new MessageResponse
            {
                Message = "If an account exists for that email, a reset link has been sent."
            });
        }

        [AllowAnonymous]
        [HttpPost("reset-password")]
        [EnableRateLimiting("fixed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest resetPasswordRequest)
        {
            await authService.ResetPassword(resetPasswordRequest, HttpContext.RequestAborted);

            return Ok(new MessageResponse
            {
                Message = "Password reset successful"
            });
        }

        [HttpGet("csrf-token")]
        [AllowAnonymous]
        public IActionResult GenerateCsrfToken()
        {
            var tokens = antiforgery.GetAndStoreTokens(HttpContext);
            Response.Headers.CacheControl = "no-store";

            return Ok(new CsrfTokenResponse
            {
                Token = tokens.RequestToken!
            });
        }
    }
}
