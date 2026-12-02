
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.DTOs
{
    public class CreateCropListingRequest
    {
        [Range(1, int.MaxValue)]
        public int FarmerId { get; set; }

        [Required]
        [StringLength(100)]
        public string CropName { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal QuantityAvailable { get; set; }

        [Required]
        [StringLength(20)]
        public string Unit { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "999999999")]
        public decimal? PricePerUnit { get; set; }

        [Required]
        [StringLength(200)]
        public string Location { get; set; } = string.Empty;

        public DateTime? HarvestDate { get; set; }
    }
}
