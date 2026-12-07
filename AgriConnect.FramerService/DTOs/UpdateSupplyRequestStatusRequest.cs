using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.DTOs
{
    public class UpdateSupplyRequestStatusRequest
    {
        [Required]
        [StringLength(30)]
        public string RequestStatus { get; set; } = string.Empty;
    }
}
