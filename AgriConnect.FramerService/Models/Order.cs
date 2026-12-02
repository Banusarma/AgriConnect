
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.Models
{
    public class Order
    {
        [Key]
        public int OrderId { get; set; }

        [Range(1, int.MaxValue)]
        public int RequestId { get; set; }

        [Range(1, int.MaxValue)]
        public int ResponseId { get; set; }

        [Range(1, int.MaxValue)]
        public int FarmerId { get; set; }

        [Range(1, int.MaxValue)]
        public int SupplierId { get; set; }

        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "99999999.99")]
        public decimal Quantity { get; set; }

        [Required]
        [StringLength(20)]
        public string Unit { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string DeliveryLocation { get; set; } = string.Empty;

        public DateTime PreferredDate { get; set; }

        [Range(typeof(decimal), "0.01", "99999999.99")]
        public decimal PricePerUnit { get; set; }

        [Range(typeof(decimal), "0", "99999999.99")]
        public decimal DeliveryCharge { get; set; }

        [Range(typeof(decimal), "0", "9999999999.99")]
        public decimal TotalAmount { get; set; }

        [Required]
        [StringLength(30)]
        public string OrderStatus { get; set; } = "Confirmed";

        public DateTime CreatedAt { get; set; }
    }
}
