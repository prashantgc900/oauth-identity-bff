using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace OAuthAndIdentity.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "FirstName is required")]
        public string FirstName { get; set; } = null!;

        [Required(ErrorMessage = "LastName is required")]
        public string LastName { get; set; } = null!;
    }
}
