using System.ComponentModel.DataAnnotations;

namespace AgriConnect.OfficerService.DTOs
{
    public class CreateOfficerActivityRequest
    {
        [Range(1, int.MaxValue)]
        public int OfficerId { get; set; }

        [Range(1, int.MaxValue)]
        public int? RequestId { get; set; }

        [Required]
        [StringLength(50)]
        [RegularExpression(@".*\S.*",
    ErrorMessage = "Activity type cannot contain only spaces.")]
        public string ActivityType { get; set; } = string.Empty;

        [StringLength(500)]
        public string? ActivityDescription { get; set; }
    }
}