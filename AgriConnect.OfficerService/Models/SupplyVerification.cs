using System.ComponentModel.DataAnnotations;

namespace AgriConnect.OfficerService.Models
{
    public class SupplyVerification
    {
        public int VerificationId { get; set; }

        [Range(1, int.MaxValue)]
        public int RequestId { get; set; }

        [Range(1, int.MaxValue)]
        public int? ResponseId { get; set; }

        [Range(1, int.MaxValue)]
        public int OfficerId { get; set; }

        [Required]
        [RegularExpression("^(Pending|Verified|Rejected)$",
    ErrorMessage = "Invalid verification status.")]
        [StringLength(30)]
        public string VerificationStatus { get; set; } = "Pending";

        [StringLength(500)]
        public string? VerificationRemarks { get; set; }

        public DateTime? VerifiedAt { get; set; }
    }
}