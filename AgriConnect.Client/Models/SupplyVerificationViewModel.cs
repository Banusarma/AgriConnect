
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Client.Models
{
    public class SupplyVerificationViewModel
    {
        [Range(1, int.MaxValue)]
        public int RequestId { get; set; }

        [Range(1, int.MaxValue)]
        public int ResponseId { get; set; }

        [Required]
        [RegularExpression(
            "^(?i:Pending|Verified|Rejected)$",
            ErrorMessage = "Status must be Pending, Verified or Rejected.")]
        [StringLength(30)]
        public string VerificationStatus { get; set; } = "Pending";

        [StringLength(500)]
        public string? VerificationRemarks { get; set; }
    }
}
