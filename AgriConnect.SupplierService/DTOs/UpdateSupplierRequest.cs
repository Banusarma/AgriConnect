
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierService.DTOs
{
    public class UpdateSupplierRequest
    {
        [Required]
        [StringLength(100)]
        public string CompanyName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ContactPerson { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? District { get; set; }
    }
}
