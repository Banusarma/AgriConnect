
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierService.DTOs
{
    public class UpdateSupplierResponseStatusRequest
    {
        [Required]
        [StringLength(30)]
        [RegularExpression(
            "^(?i:Pending|Verified|Rejected)$",
            ErrorMessage = "Status must be Pending, Verified or Rejected.")]
        public string ResponseStatus { get; set; } = "Pending";
    }
}
