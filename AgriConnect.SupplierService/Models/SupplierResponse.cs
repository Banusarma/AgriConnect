
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierService.Models
{
    public class SupplierResponse
    {
        [Key]
        public int ResponseId { get; set; }

        [Range(1, int.MaxValue)]
        public int SupplierId { get; set; }

        [Range(1, int.MaxValue)]
        public int RequestId { get; set; }

        [Range(typeof(decimal), "0.01", "99999999.99")]
        public decimal OfferedPrice { get; set; }

        [Range(typeof(decimal), "0.01", "99999999.99")]
        public decimal AvailableQuantity { get; set; }


        [Range(1, 365)]
        public int EstimatedDeliveryDays { get; set; }

        [Range(typeof(decimal), "0", "99999999.99")]
        public decimal DeliveryCharge { get; set; }
        [StringLength(500)]
        public string? ResponseMessage { get; set; }

        [Required]
        [StringLength(30)]
        public string ResponseStatus { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; }
    }
}
