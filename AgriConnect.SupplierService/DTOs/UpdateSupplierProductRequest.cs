
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierService.DTOs
{
    public class UpdateSupplierProductRequest
    {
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

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal UnitPrice { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal AvailableStock { get; set; }

        public bool IsAvailable { get; set; }
    }
}
