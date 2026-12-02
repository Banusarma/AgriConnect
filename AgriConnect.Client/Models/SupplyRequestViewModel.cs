using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Client.Models
{
    public class SupplyRequestViewModel
    {
        [Required]
        public string ProductName { get; set; } = string.Empty;

        [Range(0.01, 999999999)]
        public decimal Quantity { get; set; }

        [Required]
        public string Unit { get; set; } = string.Empty;

        [Required]
        public string DeliveryLocation { get; set; } = string.Empty;

        [Required]
        public string District { get; set; } = string.Empty;

        public DateTime? PreferredDate { get; set; }

        public string? Description { get; set; }
    }
}
