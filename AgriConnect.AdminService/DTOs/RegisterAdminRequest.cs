
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.DTOs
{
    public class RegisterAdminRequest
    {
        [Required]
        [StringLength(50)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(50)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [RegularExpression(@"^(?=.*\S).+$",
            ErrorMessage = "Password cannot contain only whitespace.")]
        public string Password { get; set; } = string.Empty;

        [StringLength(10)]
        public string? Phone { get; set; }
    }
}
