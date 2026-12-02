
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.DTOs
{
    public class CreateUserManagementRequest
    {
        [Range(1, int.MaxValue)]
        public int UserId { get; set; }

        [Required]
        [RegularExpression("^(Farmer|Supplier|Officer)$",
            ErrorMessage = "UserRole must be Farmer, Supplier or Officer.")]
        [StringLength(50)]
        public string UserRole { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [RegularExpression("^(Active|Inactive)$",
            ErrorMessage = "AccountStatus must be Active or Inactive.")]
        [StringLength(30)]
        public string? AccountStatus { get; set; }
    }
}
