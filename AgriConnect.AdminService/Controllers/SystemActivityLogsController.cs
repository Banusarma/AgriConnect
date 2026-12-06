
using AgriConnect.AdminService.Data;
using AgriConnect.AdminService.DTOs;
using AgriConnect.AdminService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.AdminService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class SystemActivityLogsController : ControllerBase
    {
        private readonly AdminDbContext _context;

        public SystemActivityLogsController(AdminDbContext context)
        {
            _context = context;
        }

        // GET: api/SystemActivityLogs
        [HttpGet]
        public async Task<IActionResult> GetAllLogs()
        {
            var logs = await _context.SystemActivityLogs
                .AsNoTracking()
                .OrderByDescending(x => x.ActivityDate)
                .ToListAsync();

            return Ok(logs);
        }

        // GET: api/SystemActivityLogs/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetLog(int id)
        {
            if (id <= 0)
                return BadRequest(new { message = "Invalid log ID." });

            var log = await _context.SystemActivityLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.LogId == id);

            if (log == null)
                return NotFound(new { message = "Activity log not found." });

            return Ok(log);
        }

        // GET: api/SystemActivityLogs/user/5
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetLogsByUser(int userId)
        {
            if (userId <= 0)
                return BadRequest(new { message = "Invalid user ID." });

            var logs = await _context.SystemActivityLogs
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.ActivityDate)
                .ToListAsync();

            return Ok(logs);
        }

        // POST: api/SystemActivityLogs
        [HttpPost]
        public async Task<IActionResult> CreateLog(
            [FromBody] CreateActivityLogRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.ActivityType))
            {
                return BadRequest(new
                {
                    message = "Activity type is required."
                });
            }

            if (request.UserId.HasValue && request.UserId.Value <= 0)
            {
                return BadRequest(new
                {
                    message = "Invalid user ID."
                });
            }

            var log = new SystemActivityLog
            {
                UserId = request.UserId,
                UserRole = request.UserRole?.Trim(),
                ActivityType = request.ActivityType.Trim(),
                ActivityDescription = request.ActivityDescription?.Trim(),
                ActivityDate = DateTime.UtcNow
            };

            _context.SystemActivityLogs.Add(log);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetLog),
                new { id = log.LogId },
                log);
        }

        // PUT: api/SystemActivityLogs/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateLog(
            int id,
            [FromBody] UpdateActivityLogRequest request)
        {
            if (id <= 0)
                return BadRequest(new { message = "Invalid log ID." });

            if (request == null ||
                string.IsNullOrWhiteSpace(request.ActivityType))
            {
                return BadRequest(new
                {
                    message = "Activity type is required."
                });
            }

            if (request.UserId.HasValue && request.UserId.Value <= 0)
            {
                return BadRequest(new
                {
                    message = "Invalid user ID."
                });
            }

            var log = await _context.SystemActivityLogs
                .FirstOrDefaultAsync(x => x.LogId == id);

            if (log == null)
                return NotFound(new { message = "Activity log not found." });

            log.UserId = request.UserId;
            log.UserRole = request.UserRole?.Trim();
            log.ActivityType = request.ActivityType.Trim();
            log.ActivityDescription = request.ActivityDescription?.Trim();

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Activity log updated successfully.",
                log
            });
        }

        // DELETE: api/SystemActivityLogs/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteLog(int id)
        {
            if (id <= 0)
                return BadRequest(new { message = "Invalid log ID." });

            var log = await _context.SystemActivityLogs
                .FirstOrDefaultAsync(x => x.LogId == id);

            if (log == null)
                return NotFound(new { message = "Activity log not found." });

            _context.SystemActivityLogs.Remove(log);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Activity log deleted successfully."
            });
        }
    }
}
