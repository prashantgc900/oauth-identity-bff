using System.ComponentModel.DataAnnotations;

namespace OAuthAndIdentity.Dtos.Request
{
    public class AddRoleRequest
    {
        [Required(ErrorMessage = "Roles is required")]
        [MinLength(1, ErrorMessage = "At least one role is required")]
        public IReadOnlyList<string> Roles { get; set; } = null!;
    }
}
