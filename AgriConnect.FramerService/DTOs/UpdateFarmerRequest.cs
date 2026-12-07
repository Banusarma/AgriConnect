
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.DTOs
{
    public class UpdateFarmerRequest
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? District { get; set; }
    }
}
