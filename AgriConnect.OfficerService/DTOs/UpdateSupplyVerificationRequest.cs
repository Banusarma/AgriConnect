using System.ComponentModel.DataAnnotations;

namespace AgriConnect.OfficerService.DTOs
{
    public class UpdateSupplyVerificationRequest
    {
        [Required]
        [RegularExpression("^(?i:Pending|Verified|Rejected)$",
    ErrorMessage = "Status must be Pending, Verified or Rejected.")]
        [StringLength(30)]
        public string VerificationStatus { get; set; } = "Pending";

        [StringLength(500)]
        public string? VerificationRemarks { get; set; }
    }
}