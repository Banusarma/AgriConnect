
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.DTOs
{
    public class UpdatePaymentStatusRequest
    {
        [Required]
        [StringLength(30)]
        public string PaymentStatus { get; set; } = string.Empty;
    }
}
