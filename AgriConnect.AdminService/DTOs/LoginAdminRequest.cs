
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.DTOs
{
    public class LoginAdminRequest
    {
        [Required]
        [EmailAddress]
        [StringLength(50)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Password { get; set; } = string.Empty;
    }
}
