
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.Models
{
    public class SupplyRequest
    {
        [Key]
        public int RequestId { get; set; }

        [Range(1, int.MaxValue)]
        public int FarmerId { get; set; }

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

        [Required]
        [StringLength(100)]
        public string District { get; set; } = string.Empty;

        public DateTime PreferredDate { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [StringLength(30)]
        public string RequestStatus { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; }
    }
}
