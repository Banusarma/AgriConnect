using System.ComponentModel.DataAnnotations;

namespace AgriConnect.OfficerService.DTOs
{
    public class RegisterOfficerRequest
    {
        [Required]
        [StringLength(50)]
        [RegularExpression(@".*\S.*",
    ErrorMessage = "Full name cannot contain only spaces.")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(50)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        [MaxLength(100)]
        [RegularExpression(@".*\S.*",
          ErrorMessage = "Password cannot contain only spaces.")]
        public string Password { get; set; } = string.Empty;

        [Phone]
        [StringLength(10)]
        public string? Phone { get; set; }

        [StringLength(50)]
        public string? District { get; set; }

        [StringLength(50)]
        public string? Designation { get; set; }
    }
}