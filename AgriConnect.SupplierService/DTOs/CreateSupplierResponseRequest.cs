
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierService.DTOs
{
    public class CreateSupplierResponseRequest
    {
        [Range(1, int.MaxValue)]
        public int RequestId { get; set; }

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal OfferedPrice { get; set; }

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal AvailableQuantity { get; set; }

        [Range(1, 365)]
        public int EstimatedDeliveryDays { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal DeliveryCharge { get; set; }

        [StringLength(500)]
        public string? ResponseMessage { get; set; }

        [Range(1, int.MaxValue)]
        public int SupplierId { get; set; }
    }
}
