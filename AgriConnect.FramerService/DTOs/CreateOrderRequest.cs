using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.DTOs
{
    public class CreateOrderRequest
    {
        [Range(1, int.MaxValue)]
        public int RequestId { get; set; }

        [Range(1, int.MaxValue)]
        public int ResponseId { get; set; }

        [Range(1, int.MaxValue)]
        public int FarmerId { get; set; }
    }
}
