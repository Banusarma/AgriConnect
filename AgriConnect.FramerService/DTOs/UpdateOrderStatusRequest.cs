
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.DTOs
{
    public class UpdateOrderStatusRequest
    {
        [Required]
        [StringLength(30)]
        [RegularExpression(
            "^(?i:Processing|Dispatched|Delivered)$",
            ErrorMessage = "Invalid order status.")]
        public string OrderStatus { get; set; } = string.Empty;
    }
}
