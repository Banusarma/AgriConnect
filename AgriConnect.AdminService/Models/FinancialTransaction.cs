
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.Models
{
    public class FinancialTransaction
    {
        [Key]
        public int FinancialTransactionId { get; set; }

        [Range(1, int.MaxValue)]
        public int OrderId { get; set; }

        [Range(1, int.MaxValue)]
        public int FarmerId { get; set; }

        [Range(1, int.MaxValue)]
        public int SupplierId { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999.99")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; } = string.Empty;

        public DateTime PaymentDate { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentStatus { get; set; } = "Pending";

        [StringLength(100)]
        public string? ReferenceNumber { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
