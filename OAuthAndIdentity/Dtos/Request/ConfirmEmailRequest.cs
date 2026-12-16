using System.ComponentModel.DataAnnotations;

namespace OAuthAndIdentity.Dtos.Request
{
    public class ConfirmEmailRequest
    {
        [Required(ErrorMessage = "UserId is required")]
        public string UserId { get; set; } = null!;

        [Required(ErrorMessage = "Token is required")]
        public string Token { get; set; } = null!;
    }
}
