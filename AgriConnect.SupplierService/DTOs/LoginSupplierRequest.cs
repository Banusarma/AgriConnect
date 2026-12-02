
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierService.DTOs
{
    public class LoginSupplierRequest
    {
        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Password { get; set; } = string.Empty;
    }
}
