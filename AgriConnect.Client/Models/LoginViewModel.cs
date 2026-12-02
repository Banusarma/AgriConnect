
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Client.Models
{
    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a login role.")]
        [RegularExpression(
            "^(Farmer|Supplier|Officer|Admin)$",
            ErrorMessage = "Please select a valid login role.")]
        public string Role { get; set; } = string.Empty;
    }
}
