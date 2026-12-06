
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.AdminService.DTOs
{
    public class UpdateAdminRequest
    {
        [Required]
        [StringLength(50)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(10)]
        public string? Phone { get; set; }
    }
}
