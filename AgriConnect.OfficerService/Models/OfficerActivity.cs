using System.ComponentModel.DataAnnotations;

namespace AgriConnect.OfficerService.Models
{
    public class OfficerActivity
    {
        public int ActivityId { get; set; }

        [Range(1, int.MaxValue)]
        public int OfficerId { get; set; }

        [Range(1, int.MaxValue)]
        public int? RequestId { get; set; }

        [Required]
        [StringLength(50)]
        public string ActivityType { get; set; } = string.Empty;

        [StringLength(500)]
        public string? ActivityDescription { get; set; }

        public DateTime ActivityDate { get; set; } = DateTime.UtcNow;
    }
}