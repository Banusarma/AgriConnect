using System.ComponentModel.DataAnnotations;

namespace AgriConnect.OfficerService.DTOs
{
    public class UpdateOfficerActivityRequest
    {
        [Required]
        [StringLength(50)]
        [RegularExpression(@".*\S.*",
     ErrorMessage = "Activity type cannot contain only spaces.")]
        public string ActivityType { get; set; } = string.Empty;

        [StringLength(500)]
        public string? ActivityDescription { get; set; }

        [Range(1, int.MaxValue)]
        public int? RequestId { get; set; }
    }
}