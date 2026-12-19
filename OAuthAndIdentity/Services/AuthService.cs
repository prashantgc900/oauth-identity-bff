using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using OAuthAndIdentity.Data;
using OAuthAndIdentity.Dtos.Request;
using OAuthAndIdentity.Dtos.Response;
using OAuthAndIdentity.Exceptions;
using OAuthAndIdentity.Models;
using System.Data;
using System.Security.Claims;
using System.Text;

namespace OAuthAndIdentity.Services
{
    public interface IAuthService
    {
        Task ConfirmEmail(ConfirmEmailRequest confirmEmailRequest, CancellationToken token);
        Task LoginUser(LoginUserRequest loginUserRequest, CancellationToken token);
        Task LogOut();
        Task ExternalCallBack(CancellationToken token);
        Task RegisterUser(RegisterUserRequest registerUserRequest, CancellationToken token);
        Task ForgotPassword(ForgotPasswordRequest request, CancellationToken token);
        Task ResetPassword(ResetPasswordRequest request, CancellationToken token);
    }

    public class AuthService(ApplicationDbContext context, 
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailService emailService,
        IConfiguration configuration) : IAuthService
    {
        public async Task RegisterUser(RegisterUserRequest registerUserRequest, CancellationToken token)
        {
            using var transaction = await context.Database.BeginTransactionAsync(token);

            var newUser = new ApplicationUser
            {
                FirstName = registerUserRequest.FirstName,
                LastName = registerUserRequest.LastName,
                Email = registerUserRequest.Email,
                EmailConfirmed = false,
                UserName = registerUserRequest.Email
            };

            var result = await userManager.CreateAsync(newUser, registerUserRequest.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new RegisterUserException(errors);
            }

            var roleAdd = await userManager.AddToRoleAsync(newUser, "User");

            if (!roleAdd.Succeeded)
            {
                var errors = string.Join(", ", roleAdd.Errors.Select(e => e.Description));
                throw new RegisterUserException(errors);
            }

            await transaction.CommitAsync(token);

            var confirmationCode = await userManager.GenerateEmailConfirmationTokenAsync(newUser);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(confirmationCode));
            var encodedUserId = Uri.EscapeDataString(newUser.Id);

            var baseUrl = configuration["EndPoints:BaseUrl"];

            var confirmationEmailLink = baseUrl + $"/api/auth/confirm-email?userId={encodedUserId}&token={encodedToken}";
            var emailBody = $"Click on following link to confirm your email: {confirmationEmailLink}";

            await emailService.SendEmailAsync([newUser.Email], "Confirm your email", emailBody, token);
        }

        public async Task LoginUser(LoginUserRequest loginUserRequest, CancellationToken token)
        {
            var user = await userManager.FindByEmailAsync(loginUserRequest.Email);

            if (user is null)
            {
                throw new UserLoginException("Invalid login credentials");
            };

            var result = await signInManager.PasswordSignInAsync(user, loginUserRequest.Password, isPersistent: true, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                throw new UserLoginException("User is locked");
            }

            if (result.IsNotAllowed)
            {
                throw new UserLoginException("Email is not confirmed");
            }

            if (!result.Succeeded)
            {
                throw new UserLoginException("Invalid login credentials");
            }
        }

        public async Task LogOut()
        {
            await signInManager.SignOutAsync();
        }

        public async Task ConfirmEmail(ConfirmEmailRequest confirmEmailRequest, CancellationToken cancellationToken)
        {
            var user = await userManager.FindByIdAsync(confirmEmailRequest.UserId);

            if (user is null)
            {
                throw new ConfirmEmailException("Error in confirming email");
            }

            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(confirmEmailRequest.Token));

            var result = await userManager.ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new ConfirmEmailException(errors);
            }
        }

        public async Task ExternalCallBack(CancellationToken token)
        {
            var info = await signInManager.GetExternalLoginInfoAsync();

            if (info is null)
            {
                throw new ExternalCallBackUnauthorizedException("External login information is missing");
            }

            // Step 1: Check if oauth account is linked
            var existingUser = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);

            if (existingUser is not null)
            {
                var signInUser = await signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: false);

                if (!signInUser.Succeeded)
                {
                    throw new ExternalCallBackUnauthorizedException("Callback failed");
                }

                return;
            }

            // Step 2: OAuth new account
            var email = info.Principal.FindFirstValue(ClaimTypes.Email) ?? info.Principal.FindFirstValue("email");

            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ExternalCallBackBadRequestException("Email is required");
            }
            
            // Step 3: Do not link account by matching email
            var emailUser = await userManager.FindByEmailAsync(email);

            if (emailUser is not null)
            {
                throw new ConflictException("An account with email already exists");
            }

            // Step 4: Create new identity
            using var transaction = await context.Database.BeginTransactionAsync(token);

            var newUser = new ApplicationUser
            {
                FirstName = info.Principal.FindFirstValue(ClaimTypes.GivenName) ?? info.Principal.FindFirstValue("given_name") ?? "",
                LastName = info.Principal.FindFirstValue(ClaimTypes.Surname) ?? info.Principal.FindFirstValue("family_name") ?? "",
                Email = email,
                UserName = email,
                EmailConfirmed = true
            };

            var userCreateResult = await userManager.CreateAsync(newUser);

            if (!userCreateResult.Succeeded)
            {
                var errors = string.Join(", ", userCreateResult.Errors.Select(e => e.Description));
                throw new ExternalCallBackBadRequestException(errors);
            }

            // Step 5: Assign Default role
            var roleAddResult = await userManager.AddToRoleAsync(newUser, "User");

            if (!roleAddResult.Succeeded)
            {
                var errors = string.Join(", ", roleAddResult.Errors.Select(e => e.Description));
                throw new ExternalCallBackBadRequestException(errors);
            }

            // Step 6: Link OAuth Account
            var linkAccountResult = await userManager.AddLoginAsync(newUser, info);

            if (!linkAccountResult.Succeeded)
            {
                var errors = string.Join(", ", linkAccountResult.Errors.Select(e => e.Description));
                throw new ExternalCallBackBadRequestException(errors);
            }

            await transaction.CommitAsync(token);
            
            var result = await signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: false);

            if (!result.Succeeded)
            {
                throw new ExternalCallBackUnauthorizedException("Callback failed");
            }
        }

        public async Task ForgotPassword(ForgotPasswordRequest request, CancellationToken token)
        {
            var user = await userManager.FindByEmailAsync(request.Email);

            if (user is null)
            {
                return;
            }

            var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(resetToken));
            var encodedUserId = Uri.EscapeDataString(user.Id);

            var resetLink = configuration["EndPoints:BaseUrl"] + $"/api/auth/reset-password?userId={encodedUserId}&token={encodedToken}";
            var emailBody = $"Click on following link to reset your password: {resetLink}";

            await emailService.SendEmailAsync([user.Email!], "Reset Your Password", emailBody, token);
        }

        public async Task ResetPassword(ResetPasswordRequest request, CancellationToken token)
        {
            var user = await userManager.FindByIdAsync(request.UserId);

            if (user is null)
            {
                throw new BadHttpRequestException("Error in resetting password");
            }

            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));

            var result = await userManager.ResetPasswordAsync(user, decodedToken, request.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new BadHttpRequestException(errors);
            }

            // Security stamp is Identity’s session version; after password reset we rotate it so previously issued cookies are no longer valid.
            await userManager.UpdateSecurityStampAsync(user);
            await signInManager.SignOutAsync();
        }
    }
}
