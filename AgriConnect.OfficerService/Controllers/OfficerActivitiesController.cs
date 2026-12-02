
using AgriConnect.OfficerService.Data;
using AgriConnect.OfficerService.DTOs;
using AgriConnect.OfficerService.Models;
using AgriConnect.OfficerService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.OfficerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OfficerActivitiesController : ControllerBase
    {
        private readonly OfficerDbContext _context;
        private readonly ActivityLogger _activityLogger;

        public OfficerActivitiesController(
            OfficerDbContext context,
            ActivityLogger activityLogger)
        {
            _context = context;
            _activityLogger = activityLogger;
        }

        // Get authenticated Officer ID from JWT.
        private int? GetCurrentOfficerId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id) && id > 0)
                return id;

            return null;
        }

        // GET: api/OfficerActivities
        // Only Admins can view all activities.
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllActivities()
        {
            var activities = await _context.OfficerActivities
                .AsNoTracking()
                .OrderByDescending(a => a.ActivityDate)
                .ToListAsync();

            return Ok(activities);
        }

        // GET: api/OfficerActivities/5
        // Officers can view only their own activities.
        // Admins can view any activity.
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetActivityById(int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    Message = "Invalid activity ID."
                });
            }

            var activity = await _context.OfficerActivities
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.ActivityId == id);

            if (activity == null)
            {
                return NotFound(new
                {
                    Message = "Activity not found."
                });
            }

            if (User.IsInRole("Officer") &&
                GetCurrentOfficerId() != activity.OfficerId)
            {
                return Forbid();
            }

            return Ok(activity);
        }

        // GET: api/OfficerActivities/officer/5
        // Officers can view their own activity history.
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet("officer/{officerId}")]
        public async Task<IActionResult> GetActivitiesByOfficer(
            int officerId)
        {
            if (officerId <= 0)
            {
                return BadRequest(new
                {
                    Message = "Invalid officer ID."
                });
            }

            if (User.IsInRole("Officer") &&
                GetCurrentOfficerId() != officerId)
            {
                return Forbid();
            }

            var activities = await _context.OfficerActivities
                .AsNoTracking()
                .Where(a => a.OfficerId == officerId)
                .OrderByDescending(a => a.ActivityDate)
                .ToListAsync();

            return Ok(activities);
        }

        // GET: api/OfficerActivities/request/5
        // Officers can view their own records for a request.
        // Admins can view all records for that request.
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet("request/{requestId}")]
        public async Task<IActionResult> GetActivitiesByRequest(
            int requestId)
        {
            if (requestId <= 0)
            {
                return BadRequest(new
                {
                    Message = "Invalid request ID."
                });
            }

            var query = _context.OfficerActivities
                .AsNoTracking()
                .Where(a => a.RequestId == requestId);

            if (User.IsInRole("Officer"))
            {
                int? officerId = GetCurrentOfficerId();

                if (officerId == null)
                    return Forbid();

                query = query.Where(a =>
                    a.OfficerId == officerId.Value);
            }

            var activities = await query
                .OrderByDescending(a => a.ActivityDate)
                .ToListAsync();

            return Ok(activities);
        }

        // POST: api/OfficerActivities
        // Officers can create activities only for themselves.
        [Authorize(Roles = "Officer")]
        [HttpPost]
        public async Task<IActionResult> CreateActivity(
            [FromBody] CreateOfficerActivityRequest request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    Message = "Activity details are required."
                });
            }

            int? officerId = GetCurrentOfficerId();

            if (officerId == null)
                return Forbid();

            if (request.OfficerId != officerId.Value)
                return Forbid();

            if (request.RequestId.HasValue &&
                request.RequestId.Value <= 0)
            {
                return BadRequest(new
                {
                    Message = "Invalid supply request ID."
                });
            }

            if (string.IsNullOrWhiteSpace(request.ActivityType))
            {
                return BadRequest(new
                {
                    Message = "Activity type is required."
                });
            }

            if (request.ActivityType.Trim().Length > 50 ||
                (request.ActivityDescription?.Length ?? 0) > 500)
            {
                return BadRequest(new
                {
                    Message = "Activity details exceed the allowed length."
                });
            }

            var officer = await _context.AgricultureOfficers
                .FirstOrDefaultAsync(o =>
                    o.OfficerId == officerId.Value &&
                    o.IsActive == true);

            if (officer == null)
            {
                return Forbid();
            }

            var activity = new OfficerActivity
            {
                OfficerId = officerId.Value,
                RequestId = request.RequestId,
                ActivityType = request.ActivityType.Trim(),
                ActivityDescription =
                    request.ActivityDescription?.Trim(),
                ActivityDate = DateTime.UtcNow
            };

            _context.OfficerActivities.Add(activity);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                activity.OfficerId,
                "Officer",
                "Officer Activity Creation",
                $"Officer recorded activity: {activity.ActivityType}.");

            return CreatedAtAction(
                nameof(GetActivityById),
                new { id = activity.ActivityId },
                activity);
        }

        // PUT: api/OfficerActivities/5
        // Officers can update only their own activities.
        // Admins can update any activity.
        [Authorize(Roles = "Officer,Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateActivity(
            int id,
            [FromBody] UpdateOfficerActivityRequest request)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    Message = "Invalid activity ID."
                });
            }

            if (request == null)
            {
                return BadRequest(new
                {
                    Message = "Activity details are required."
                });
            }

            if (string.IsNullOrWhiteSpace(request.ActivityType) ||
                request.ActivityType.Trim().Length > 50 ||
                (request.ActivityDescription?.Length ?? 0) > 500)
            {
                return BadRequest(new
                {
                    Message = "Valid activity type and description are required."
                });
            }

            if (request.RequestId.HasValue &&
                request.RequestId.Value <= 0)
            {
                return BadRequest(new
                {
                    Message = "Invalid supply request ID."
                });
            }

            var activity = await _context.OfficerActivities
                .FirstOrDefaultAsync(a => a.ActivityId == id);

            if (activity == null)
            {
                return NotFound(new
                {
                    Message = "Activity not found."
                });
            }

            if (User.IsInRole("Officer"))
            {
                int? officerId = GetCurrentOfficerId();

                if (officerId == null ||
                    activity.OfficerId != officerId.Value)
                {
                    return Forbid();
                }

                bool officerIsActive =
                    await _context.AgricultureOfficers.AnyAsync(o =>
                        o.OfficerId == officerId.Value &&
                        o.IsActive == true);

                if (!officerIsActive)
                    return Forbid();
            }

            // Keep the original activity ownership unchanged.
            activity.RequestId = request.RequestId;
            activity.ActivityType = request.ActivityType.Trim();
            activity.ActivityDescription =
                request.ActivityDescription?.Trim();

            await _context.SaveChangesAsync();

            int? currentUserId = GetCurrentOfficerId();

            await _activityLogger.LogActivityAsync(
                currentUserId,
                User.IsInRole("Admin") ? "Admin" : "Officer",
                "Officer Activity Update",
                $"Activity {activity.ActivityId} was updated.");

            return Ok(new
            {
                Message = "Activity updated successfully.",
                activity.ActivityId,
                activity.OfficerId,
                activity.RequestId,
                activity.ActivityType,
                activity.ActivityDescription,
                activity.ActivityDate
            });
        }

        // DELETE: api/OfficerActivities/5
        // Officers can delete only their own activities.
        // Admins can delete any activity.
        [Authorize(Roles = "Officer,Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteActivity(int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    Message = "Invalid activity ID."
                });
            }

            var activity = await _context.OfficerActivities
                .FirstOrDefaultAsync(a => a.ActivityId == id);

            if (activity == null)
            {
                return NotFound(new
                {
                    Message = "Activity not found."
                });
            }

            if (User.IsInRole("Officer"))
            {
                int? officerId = GetCurrentOfficerId();

                if (officerId == null ||
                    activity.OfficerId != officerId.Value)
                {
                    return Forbid();
                }

                bool officerIsActive =
                    await _context.AgricultureOfficers.AnyAsync(o =>
                        o.OfficerId == officerId.Value &&
                        o.IsActive == true);

                if (!officerIsActive)
                    return Forbid();
            }

            int activityId = activity.ActivityId;
            int originalOfficerId = activity.OfficerId;

            _context.OfficerActivities.Remove(activity);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                GetCurrentOfficerId(),
                User.IsInRole("Admin") ? "Admin" : "Officer",
                "Officer Activity Deletion",
                $"Activity {activityId} was deleted.");

            return Ok(new
            {
                Message = "Activity deleted successfully.",
                ActivityId = activityId,
                OfficerId = originalOfficerId
            });
        }
    }
}
