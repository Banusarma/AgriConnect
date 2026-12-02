
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FramerService.Models
{
    public class CropListing
    {
        [Key]
        public int CropListingId { get; set; }

        [Range(1, int.MaxValue)]
        public int FarmerId { get; set; }

        [Required]
        [StringLength(100)]
        public string CropName { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "99999999.99")]
        public decimal QuantityAvailable { get; set; }

        [Required]
        [StringLength(20)]
        public string Unit { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "99999999.99")]
        public decimal? PricePerUnit { get; set; }

        [Required]
        [StringLength(200)]
        public string Location { get; set; } = string.Empty;

        public DateTime? HarvestDate { get; set; }

        [Required]
        [StringLength(30)]
        public string ListingStatus { get; set; } = "Available";

        public DateTime CreatedAt { get; set; }
    }
}
