
using AgriConnect.FramerService.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.FramerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Farmer")]
    public class NotificationsController : ControllerBase
    {
        private readonly FarmerDbContext _context;

        public NotificationsController(FarmerDbContext context)
        {
            _context = context;
        }

        // Get authenticated Farmer ID from JWT.
        private int? GetCurrentFarmerId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id) && id > 0)
                return id;

            return null;
        }

        // GET: api/Notifications/farmer/1
        // Farmers can only view their own notifications.
        [HttpGet("farmer/{farmerId}")]
        public async Task<IActionResult> GetFarmerNotifications(
            int farmerId)
        {
            if (farmerId <= 0)
                return BadRequest("Invalid farmer ID.");

            int? currentFarmerId = GetCurrentFarmerId();

            if (currentFarmerId == null)
                return Forbid();

            // Prevent access to another farmer's notifications.
            if (farmerId != currentFarmerId.Value)
                return Forbid();

            bool farmerExists = await _context.Farmers
                .AnyAsync(f =>
                    f.FarmerId == currentFarmerId.Value &&
                    f.IsActive);

            if (!farmerExists)
                return Forbid();

            var notifications = await _context.Notifications
                .AsNoTracking()
                .Where(n => n.FarmerId == currentFarmerId.Value)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return Ok(notifications);
        }

        // PUT: api/Notifications/1/read
        // Farmers can only mark their own notifications as read.
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid notification ID.");

            int? currentFarmerId = GetCurrentFarmerId();

            if (currentFarmerId == null)
                return Forbid();

            bool farmerIsActive = await _context.Farmers
                .AnyAsync(f =>
                    f.FarmerId == currentFarmerId.Value &&
                    f.IsActive);

            if (!farmerIsActive)
                return Forbid();

            // Find notification using both ID and authenticated Farmer ID.
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n =>
                    n.NotificationId == id &&
                    n.FarmerId == currentFarmerId.Value);

            if (notification == null)
                return NotFound("Notification not found.");

            if (notification.IsRead)
            {
                return Ok(new
                {
                    Message = "Notification is already marked as read."
                });
            }

            notification.IsRead = true;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Notification marked as read successfully.",
                notification.NotificationId,
                notification.IsRead
            });
        }
    }
}
