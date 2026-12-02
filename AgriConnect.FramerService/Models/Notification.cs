
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.Models
{
    public class Notification
    {
        [Key]
        public int NotificationId { get; set; }

        [Range(1, int.MaxValue)]
        public int FarmerId { get; set; }

        [Range(1, int.MaxValue)]
        public int OrderId { get; set; }

        [Required]
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
