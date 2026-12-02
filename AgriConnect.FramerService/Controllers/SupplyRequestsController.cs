
using AgriConnect.FramerService.Data;
using AgriConnect.FramerService.DTOs;
using AgriConnect.FramerService.Models;
using AgriConnect.FramerService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.FramerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SupplyRequestsController : ControllerBase
    {
        private readonly FarmerDbContext _context;
        private readonly ActivityLogger _activityLogger;

        public SupplyRequestsController(
            FarmerDbContext context,
            ActivityLogger activityLogger)
        {
            _context = context;
            _activityLogger = activityLogger;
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

        // POST: api/SupplyRequests
        // Only farmers can create their own supply requests.
        [Authorize(Roles = "Farmer")]
        [HttpPost]
        public async Task<IActionResult> CreateSupplyRequest(
            [FromBody] CreateSupplyRequestRequest request)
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
                return Forbid();

            var supplyRequest = new SupplyRequest
            {
                FarmerId = farmer.FarmerId,
                ProductName = request.ProductName,
                Quantity = request.Quantity,
                Unit = request.Unit,
                DeliveryLocation = request.DeliveryLocation,
                District = request.District,
                PreferredDate = request.PreferredDate,
                Description = request.Description,
                RequestStatus = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _context.SupplyRequests.Add(supplyRequest);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                farmer.FarmerId,
                "Farmer",
                "Supply Request Created",
                $"Farmer created supply request #{supplyRequest.RequestId} for {supplyRequest.ProductName}.");

            return CreatedAtAction(
                nameof(GetSupplyRequestById),
                new { id = supplyRequest.RequestId },
                new
                {
                    Message = "Supply request created successfully.",
                    supplyRequest.RequestId,
                    supplyRequest.FarmerId,
                    supplyRequest.ProductName,
                    supplyRequest.Quantity,
                    supplyRequest.Unit,
                    supplyRequest.DeliveryLocation,
                    supplyRequest.District,
                    supplyRequest.PreferredDate,
                    supplyRequest.RequestStatus,
                    supplyRequest.CreatedAt
                });
        }

        // GET: api/SupplyRequests
        // Authenticated users can view supply requests.
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllSupplyRequests()
        {
            var requests = await _context.SupplyRequests
                .AsNoTracking()
                .ToListAsync();

            return Ok(requests);
        }

        // GET: api/SupplyRequests/farmer/5
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet("farmer/{farmerId}")]
        public async Task<IActionResult> GetSupplyRequestsByFarmer(
            int farmerId)
        {
            if (farmerId <= 0)
                return BadRequest("Invalid farmer ID.");

            // Farmers can only view their own requests.
            if (User.IsInRole("Farmer") &&
                GetCurrentUserId() != farmerId)
            {
                return Forbid();
            }

            var farmerExists = await _context.Farmers
                .AnyAsync(f => f.FarmerId == farmerId);

            if (!farmerExists)
                return NotFound("Farmer not found.");

            var requests = await _context.SupplyRequests
                .AsNoTracking()
                .Where(r => r.FarmerId == farmerId)
                .ToListAsync();

            return Ok(requests);
        }

        // GET: api/SupplyRequests/5
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetSupplyRequestById(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid supply request ID.");

            var request = await _context.SupplyRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (request == null)
                return NotFound("Supply request not found.");

            // Farmers can only view their own requests.
            if (User.IsInRole("Farmer") &&
                GetCurrentUserId() != request.FarmerId)
            {
                return Forbid();
            }

            return Ok(request);
        }

        // PUT: api/SupplyRequests/5
        // Only the owner can update a supply request.
        [Authorize(Roles = "Farmer")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSupplyRequest(
            int id,
            [FromBody] CreateSupplyRequestRequest request)
        {
            int? farmerId = GetCurrentUserId();

            if (farmerId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest("Invalid supply request ID.");

            if (request.FarmerId != farmerId.Value)
                return Forbid();

            var supplyRequest = await _context.SupplyRequests
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (supplyRequest == null)
                return NotFound("Supply request not found.");

            if (supplyRequest.FarmerId != farmerId.Value)
                return Forbid();

            var farmerIsActive = await _context.Farmers
                .AnyAsync(f =>
                    f.FarmerId == farmerId.Value &&
                    f.IsActive);

            if (!farmerIsActive)
                return Forbid();

            // Keep the original FarmerId unchanged.
            supplyRequest.ProductName = request.ProductName;
            supplyRequest.Quantity = request.Quantity;
            supplyRequest.Unit = request.Unit;
            supplyRequest.DeliveryLocation = request.DeliveryLocation;
            supplyRequest.District = request.District;
            supplyRequest.PreferredDate = request.PreferredDate;
            supplyRequest.Description = request.Description;

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                farmerId.Value,
                "Farmer",
                "Supply Request Updated",
                $"Farmer updated supply request #{supplyRequest.RequestId}.");

            return Ok(new
            {
                Message = "Supply request updated successfully.",
                supplyRequest
            });
        }

        // DELETE: api/SupplyRequests/5
        // Only the owner can delete a supply request.
        [Authorize(Roles = "Farmer")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSupplyRequest(int id)
        {
            int? farmerId = GetCurrentUserId();

            if (farmerId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest("Invalid supply request ID.");

            var supplyRequest = await _context.SupplyRequests
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (supplyRequest == null)
                return NotFound("Supply request not found.");

            if (supplyRequest.FarmerId != farmerId.Value)
                return Forbid();

            int requestId = supplyRequest.RequestId;
            string productName = supplyRequest.ProductName;

            _context.SupplyRequests.Remove(supplyRequest);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                farmerId.Value,
                "Farmer",
                "Supply Request Deleted",
                $"Farmer deleted supply request #{requestId} for {productName}.");

            return Ok("Supply request deleted successfully.");
        }

        // PUT: api/SupplyRequests/5/status
        // Officers and Admins can change verification status.
        [Authorize(Roles = "Officer,Admin")]
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateSupplyRequestStatus(
            int id,
            [FromBody] UpdateSupplyRequestStatusRequest request)
        {
            if (id <= 0)
                return BadRequest("Invalid supply request ID.");

            if (request == null ||
                string.IsNullOrWhiteSpace(request.RequestStatus))
            {
                return BadRequest("Request status is required.");
            }

            var supplyRequest = await _context.SupplyRequests
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (supplyRequest == null)
                return NotFound("Supply request not found.");

            string status = request.RequestStatus.Trim();

            var allowedStatuses = new[]
            {
                "Pending",
                "Verified",
                "Rejected"
            };

            if (!allowedStatuses.Contains(
                status, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(
                    "Invalid status. Use Pending, Verified or Rejected.");
            }

            supplyRequest.RequestStatus =
                allowedStatuses.First(s =>
                    s.Equals(
                        status,
                        StringComparison.OrdinalIgnoreCase));

            await _context.SaveChangesAsync();

            int? currentUserId = GetCurrentUserId();

            string currentRole =
                User.FindFirstValue(ClaimTypes.Role) ?? "Unknown";

            await _activityLogger.LogActivityAsync(
                currentUserId,
                currentRole,
                "Supply Request Status Updated",
                $"Supply request #{supplyRequest.RequestId} status changed to {supplyRequest.RequestStatus}.");

            return Ok(new
            {
                Message = "Supply request status updated successfully.",
                supplyRequest.RequestId,
                supplyRequest.RequestStatus
            });
        }
    }
}
