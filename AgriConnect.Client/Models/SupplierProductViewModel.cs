using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Client.Models
{
    public class SupplierProductViewModel
    {
        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;

        public string? Category { get; set; }

        public string? Description { get; set; }

        [Required]
        public string Unit { get; set; } = string.Empty;

        [Range(0.01, 999999999)]
        public decimal UnitPrice { get; set; }

        [Range(0, 999999999)]
        public decimal AvailableStock { get; set; }

        public bool IsAvailable { get; set; } = true;
    }
}
