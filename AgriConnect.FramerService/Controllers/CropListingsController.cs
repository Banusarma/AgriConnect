
using AgriConnect.FramerService.Data;
using AgriConnect.FramerService.DTOs;
using AgriConnect.FramerService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.FramerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CropListingsController : ControllerBase
    {
        private readonly FarmerDbContext _context;

        public CropListingsController(FarmerDbContext context)
        {
            _context = context;
        }

        // Get authenticated user ID from JWT.
        private int? GetCurrentUserId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id) && id > 0)
                return id;

            return null;
        }

        // POST: api/CropListings
        // Only farmers can create their own crop listings.
        [Authorize(Roles = "Farmer")]
        [HttpPost]
        public async Task<IActionResult> CreateCropListing(
            [FromBody] CreateCropListingRequest request)
        {
            int? farmerId = GetCurrentUserId();

            if (farmerId == null)
                return Forbid();

            // Prevent submitting another farmer's ID.
            if (request.FarmerId != farmerId.Value)
                return Forbid();

            var farmer = await _context.Farmers
                .FirstOrDefaultAsync(f =>
                    f.FarmerId == farmerId.Value &&
                    f.IsActive);

            if (farmer == null)
            {
                return Forbid();
            }

            var cropListing = new CropListing
            {
                FarmerId = farmer.FarmerId,
                CropName = request.CropName,
                QuantityAvailable = request.QuantityAvailable,
                Unit = request.Unit,
                PricePerUnit = request.PricePerUnit,
                Location = request.Location,
                HarvestDate = request.HarvestDate,
                ListingStatus = "Available",
                CreatedAt = DateTime.UtcNow
            };

            _context.CropListings.Add(cropListing);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCropListingById),
                new { id = cropListing.CropListingId },
                new
                {
                    Message = "Crop listing created successfully.",
                    cropListing
                });
        }

        // GET: api/CropListings
        // Authenticated users can view available crop listings.
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllCropListings()
        {
            var cropListings = await _context.CropListings
                .AsNoTracking()
                .ToListAsync();

            return Ok(cropListings);
        }

        // GET: api/CropListings/farmer/5
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet("farmer/{farmerId}")]
        public async Task<IActionResult> GetCropListingsByFarmer(
            int farmerId)
        {
            if (farmerId <= 0)
                return BadRequest("Invalid farmer ID.");

            // Farmers can only view their own listings.
            if (User.IsInRole("Farmer") &&
                GetCurrentUserId() != farmerId)
            {
                return Forbid();
            }

            var farmerExists = await _context.Farmers
                .AnyAsync(f => f.FarmerId == farmerId);

            if (!farmerExists)
            {
                return NotFound("Farmer not found.");
            }

            var cropListings = await _context.CropListings
                .AsNoTracking()
                .Where(c => c.FarmerId == farmerId)
                .ToListAsync();

            return Ok(cropListings);
        }

        // GET: api/CropListings/1
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCropListingById(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid crop listing ID.");

            var cropListing = await _context.CropListings
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.CropListingId == id);

            if (cropListing == null)
            {
                return NotFound("Crop listing not found.");
            }

            // Farmers can only view their own listing.
            if (User.IsInRole("Farmer") &&
                GetCurrentUserId() != cropListing.FarmerId)
            {
                return Forbid();
            }

            return Ok(cropListing);
        }

        // PUT: api/CropListings/1
        // Only the owner can update a crop listing.
        [Authorize(Roles = "Farmer")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCropListing(
            int id,
            [FromBody] CreateCropListingRequest request)
        {
            int? farmerId = GetCurrentUserId();

            if (farmerId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest("Invalid crop listing ID.");

            // Do not allow a different FarmerId in the request.
            if (request.FarmerId != farmerId.Value)
                return Forbid();

            var cropListing = await _context.CropListings
                .FirstOrDefaultAsync(c =>
                    c.CropListingId == id);

            if (cropListing == null)
            {
                return NotFound("Crop listing not found.");
            }

            // Check ownership using the authenticated JWT.
            if (cropListing.FarmerId != farmerId.Value)
            {
                return Forbid();
            }

            var farmerIsActive = await _context.Farmers
                .AnyAsync(f =>
                    f.FarmerId == farmerId.Value &&
                    f.IsActive);

            if (!farmerIsActive)
                return Forbid();

            // Keep the original FarmerId unchanged.
            cropListing.CropName = request.CropName;
            cropListing.QuantityAvailable =
                request.QuantityAvailable;
            cropListing.Unit = request.Unit;
            cropListing.PricePerUnit = request.PricePerUnit;
            cropListing.Location = request.Location;
            cropListing.HarvestDate = request.HarvestDate;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Crop listing updated successfully.",
                cropListing
            });
        }

        // DELETE: api/CropListings/1
        // Only the owner can delete a crop listing.
        [Authorize(Roles = "Farmer")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCropListing(int id)
        {
            int? farmerId = GetCurrentUserId();

            if (farmerId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest("Invalid crop listing ID.");

            var cropListing = await _context.CropListings
                .FirstOrDefaultAsync(c =>
                    c.CropListingId == id);

            if (cropListing == null)
            {
                return NotFound("Crop listing not found.");
            }

            if (cropListing.FarmerId != farmerId.Value)
            {
                return Forbid();
            }

            var farmerIsActive = await _context.Farmers
                .AnyAsync(f =>
                    f.FarmerId == farmerId.Value &&
                    f.IsActive);

            if (!farmerIsActive)
                return Forbid();

            _context.CropListings.Remove(cropListing);

            await _context.SaveChangesAsync();

            return Ok("Crop listing deleted successfully.");
        }
    }
}
