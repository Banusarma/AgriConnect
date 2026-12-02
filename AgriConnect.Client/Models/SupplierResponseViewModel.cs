using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Client.Models
{
    public class SupplierResponseViewModel
    {
        [Range(1, int.MaxValue)]
        public int RequestId { get; set; }

        [Range(0.01, 999999999)]
        public decimal OfferedPrice { get; set; }

        [Range(0.01, 999999999)]
        public decimal AvailableQuantity { get; set; }

        [Range(1, 365)]
        public int EstimatedDeliveryDays { get; set; }

        public decimal DeliveryCharge { get; set; }

        public string? ResponseMessage { get; set; }
    }
}
