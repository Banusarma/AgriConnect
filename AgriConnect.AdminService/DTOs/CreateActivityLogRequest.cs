
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.DTOs
{
    public class CreateActivityLogRequest
    {
        [Range(1, int.MaxValue)]
        public int? UserId { get; set; }

        [StringLength(50)]
        public string? UserRole { get; set; }

        [Required]
        [StringLength(50)]
        public string ActivityType { get; set; } = string.Empty;

        [StringLength(500)]
        public string? ActivityDescription { get; set; }
    }
}
