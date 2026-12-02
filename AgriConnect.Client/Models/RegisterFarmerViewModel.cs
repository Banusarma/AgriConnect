
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Client.Models
{
    public class RegisterFarmerViewModel
    {
        [Required]
        [StringLength(50)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(50)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        [MaxLength(100)]
        public string Password { get; set; } = string.Empty;

        [Phone]
        [StringLength(10)]
        public string? Phone { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        [StringLength(50)]
        public string? District { get; set; }
    }
}
