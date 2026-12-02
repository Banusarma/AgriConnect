
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.DTOs
{
    public class CreateFinancialTransactionRequest
    {
        [Range(1, int.MaxValue)]
        public int OrderId { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999.99")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; } = string.Empty;

        [StringLength(100)]
        public string? ReferenceNumber { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }
    }
}
