
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.DTOs;
using AgriConnect.SupplierService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.SupplierService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SupplierNotificationsController : ControllerBase
    {
        private readonly SupplierDbContext _context;

        public SupplierNotificationsController(
            SupplierDbContext context)
        {
            _context = context;
        }

        // Get authenticated Supplier ID from JWT.
        private int? GetCurrentSupplierId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id) && id > 0)
                return id;

            return null;
        }

        // POST: api/SupplierNotifications
        // Internal services can create supplier notifications.
        [Authorize(Roles = "InternalService")]
        [HttpPost]
        public async Task<IActionResult> CreateNotification(
            [FromBody] CreateSupplierNotificationRequest request)
        {
            if (request == null ||
                request.SupplierId <= 0 ||
                string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new
                {
                    Message = "Valid notification details are required."
                });
            }

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == request.SupplierId &&
                    s.IsActive);

            if (supplier == null)
            {
                return NotFound(new
                {
                    Message = "Active supplier not found."
                });
            }

            var notification = new SupplierNotification
            {
                SupplierId = supplier.SupplierId,
                OrderId = request.OrderId,
                Message = request.Message.Trim(),
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.SupplierNotifications.Add(notification);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetNotificationById),
                new { id = notification.NotificationId },
                new
                {
                    ResponseMessage =
                        "Supplier notification created successfully.",
                    notification.NotificationId,
                    notification.SupplierId,
                    notification.OrderId,
                    notification.Message,
                    notification.IsRead,
                    notification.CreatedAt
                });
        }

        // GET: api/SupplierNotifications/supplier/5
        // Suppliers can only view their own notifications.
        [Authorize(Roles = "Supplier")]
        [HttpGet("supplier/{supplierId}")]
        public async Task<IActionResult> GetNotificationsBySupplier(
            int supplierId)
        {
            int? currentSupplierId = GetCurrentSupplierId();

            if (currentSupplierId == null)
                return Forbid();

            if (supplierId <= 0)
                return BadRequest(new
                {
                    Message = "Invalid supplier ID."
                });

            if (supplierId != currentSupplierId.Value)
                return Forbid();

            bool supplierExists = await _context.Suppliers
                .AnyAsync(s =>
                    s.SupplierId == currentSupplierId.Value &&
                    s.IsActive);

            if (!supplierExists)
            {
                return Forbid();
            }

            var notifications = await _context.SupplierNotifications
                .AsNoTracking()
                .Where(n => n.SupplierId == currentSupplierId.Value)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new
                {
                    n.NotificationId,
                    n.SupplierId,
                    n.OrderId,
                    n.Message,
                    n.IsRead,
                    n.CreatedAt
                })
                .ToListAsync();

            return Ok(notifications);
        }

        // GET: api/SupplierNotifications/5
        // Suppliers can only view their own notifications.
        [Authorize(Roles = "Supplier")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetNotificationById(int id)
        {
            int? supplierId = GetCurrentSupplierId();

            if (supplierId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid notification ID."
                });

            var notification = await _context.SupplierNotifications
                .AsNoTracking()
                .Where(n =>
                    n.NotificationId == id &&
                    n.SupplierId == supplierId.Value)
                .Select(n => new
                {
                    n.NotificationId,
                    n.SupplierId,
                    n.OrderId,
                    n.Message,
                    n.IsRead,
                    n.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (notification == null)
            {
                return NotFound(new
                {
                    Message = "Notification not found."
                });
            }

            return Ok(notification);
        }

        // PUT: api/SupplierNotifications/supplier/5/10/read
        // Suppliers can only mark their own notifications as read.
        [Authorize(Roles = "Supplier")]
        [HttpPut("supplier/{supplierId}/{id}/read")]
        public async Task<IActionResult> MarkAsRead(
            int supplierId,
            int id)
        {
            int? currentSupplierId = GetCurrentSupplierId();

            if (currentSupplierId == null)
                return Forbid();

            if (supplierId <= 0 || id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid supplier or notification ID."
                });

            if (supplierId != currentSupplierId.Value)
                return Forbid();

            var notification = await _context.SupplierNotifications
                .FirstOrDefaultAsync(n =>
                    n.NotificationId == id &&
                    n.SupplierId == currentSupplierId.Value);

            if (notification == null)
            {
                return NotFound(new
                {
                    Message = "Notification not found for this supplier."
                });
            }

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
