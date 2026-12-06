
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.DTOs
{
    public class AdminCreateAccountRequest
    {
        [Required]
        [RegularExpression(
            "^(Farmer|Supplier|Officer)$",
            ErrorMessage = "UserRole must be Farmer, Supplier or Officer.")]
        [StringLength(20)]
        public string UserRole { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [RegularExpression(
            @"^(?=.*\S).+$",
            ErrorMessage = "Password cannot contain only whitespace.")]
        public string Password { get; set; } = string.Empty;

        // Farmer and Officer
        [StringLength(100)]
        public string? FullName { get; set; }

        // Supplier
        [StringLength(100)]
        public string? CompanyName { get; set; }

        [StringLength(100)]
        public string? ContactPerson { get; set; }

        // Common optional details
        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(255)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? District { get; set; }

        // Officer
        [StringLength(50)]
        public string? Designation { get; set; }
    }
}
