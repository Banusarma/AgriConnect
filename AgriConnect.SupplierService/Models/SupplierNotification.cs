
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierService.Models
{
    public class SupplierNotification
    {
        [Key]
        public int NotificationId { get; set; }

        [Required]
        public int SupplierId { get; set; }

        [Required]
        public int OrderId { get; set; }

        [Required]
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
