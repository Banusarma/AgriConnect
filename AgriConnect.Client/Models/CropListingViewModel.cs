using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Client.Models
{
    public class CropListingViewModel
    {
        [Required]
        public string CropName { get; set; } = string.Empty;

        [Range(0.01, 999999999)]
        public decimal QuantityAvailable { get; set; }

        [Required]
        public string Unit { get; set; } = string.Empty;

        public decimal? PricePerUnit { get; set; }

        [Required]
        public string Location { get; set; } = string.Empty;

        public DateTime? HarvestDate { get; set; }
    }
}
