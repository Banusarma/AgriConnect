using System.ComponentModel.DataAnnotations;

namespace AgriConnect.OfficerService.DTOs
{
    public class LoginOfficerRequest
    {
        [Required]
        [EmailAddress]
        [StringLength(50)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [RegularExpression(@".*\S.*",
    ErrorMessage = "Password cannot contain only spaces.")]
        public string Password { get; set; } = string.Empty;
    }
}