
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierService.Models
{
    public class SupplierProduct
    {
        [Key]
        public int ProductId { get; set; }

        [Range(1, int.MaxValue)]
        public int SupplierId { get; set; }

        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Category { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [StringLength(20)]
        public string Unit { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "99999999.99")]
        public decimal UnitPrice { get; set; }

        [Range(typeof(decimal), "0", "99999999.99")]
        public decimal AvailableStock { get; set; }
        public bool IsAvailable { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
