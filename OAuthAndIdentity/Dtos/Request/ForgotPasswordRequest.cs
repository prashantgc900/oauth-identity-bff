using System.ComponentModel.DataAnnotations;

namespace OAuthAndIdentity.Dtos.Request
{
    public class ForgotPasswordRequest
    {
        [Required(ErrorMessage = "Email is required")]
        public string Email { get; set; } = null!;
    }
}
