
using AgriConnect.OfficerService.Data;
using AgriConnect.OfficerService.DTOs;
using AgriConnect.OfficerService.Models;
using AgriConnect.OfficerService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.OfficerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AgricultureOfficersController : ControllerBase
    {
        private readonly OfficerDbContext _context;
        private readonly PasswordHasher<AgricultureOfficer> _passwordHasher;
        private readonly ActivityLogger _activityLogger;
        private readonly JwtTokenService _jwtTokenService;

        public AgricultureOfficersController(
            OfficerDbContext context,
            PasswordHasher<AgricultureOfficer> passwordHasher,
            ActivityLogger activityLogger,
            JwtTokenService jwtTokenService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _activityLogger = activityLogger;
            _jwtTokenService = jwtTokenService;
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

        // GET: api/AgricultureOfficers
        // Only Admins can view all Officers.
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllOfficers()
        {
            var officers = await _context.AgricultureOfficers
                .AsNoTracking()
                .Where(o => o.IsActive == true)
                .Select(o => new
                {
                    o.OfficerId,
                    o.FullName,
                    o.Email,
                    o.Phone,
                    o.District,
                    o.Designation,
                    o.CreatedAt,
                    o.IsActive
                })
                .ToListAsync();

            return Ok(officers);
        }

        // GET: api/AgricultureOfficers/5
        // Officers can view their own profile.
        // Admins can view any Officer profile.
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOfficerById(int id)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    message = "Invalid Officer ID."
                });

            if (User.IsInRole("Officer") &&
                GetCurrentOfficerId() != id)
            {
                return Forbid();
            }

            var officer = await _context.AgricultureOfficers
                .AsNoTracking()
                .Where(o =>
                    o.OfficerId == id &&
                    o.IsActive == true)
                .Select(o => new
                {
                    o.OfficerId,
                    o.FullName,
                    o.Email,
                    o.Phone,
                    o.District,
                    o.Designation,
                    o.CreatedAt,
                    o.IsActive
                })
                .FirstOrDefaultAsync();

            if (officer == null)
                return NotFound(new
                {
                    message = "Officer not found."
                });

            return Ok(officer);
        }

        // POST: api/AgricultureOfficers
        // POST: api/AgricultureOfficers/register
        // Only Admins can register Officers.
        // Both routes support the existing Admin API calls.
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [HttpPost("register")]
        public async Task<IActionResult> RegisterOfficer(
            [FromBody] RegisterOfficerRequest request)
        {
            if (request == null)
                return BadRequest(new
                {
                    message = "Registration details are required."
                });

            if (string.IsNullOrWhiteSpace(request.FullName) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new
                {
                    message = "Full name, email and password are required."
                });
            }

            string email =
                request.Email.Trim().ToLowerInvariant();

            bool existingOfficer = await _context.AgricultureOfficers
                .AnyAsync(o => o.Email.ToLower() == email);

            if (existingOfficer)
            {
                return Conflict(new
                {
                    message = "An officer with this email already exists."
                });
            }

            var officer = new AgricultureOfficer
            {
                FullName = request.FullName.Trim(),
                Email = email,
                Phone = string.IsNullOrWhiteSpace(request.Phone)
                    ? null
                    : request.Phone.Trim(),
                District = string.IsNullOrWhiteSpace(request.District)
                    ? null
                    : request.District.Trim(),
                Designation = string.IsNullOrWhiteSpace(request.Designation)
                    ? null
                    : request.Designation.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            officer.PasswordHash = _passwordHasher.HashPassword(
                officer,
                request.Password);

            _context.AgricultureOfficers.Add(officer);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                officer.OfficerId,
                "Officer",
                "Officer Registered",
                $"Officer {officer.FullName} was registered.");

            return CreatedAtAction(
                nameof(GetOfficerById),
                new { id = officer.OfficerId },
                new
                {
                    message = "Officer registered successfully.",
                    officer.OfficerId,
                    officer.FullName,
                    officer.Email,
                    officer.Phone,
                    officer.District,
                    officer.Designation,
                    officer.CreatedAt,
                    officer.IsActive
                });
        }

        // POST: api/AgricultureOfficers/login
        // Public login endpoint.
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> LoginOfficer(
            [FromBody] LoginOfficerRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new
                {
                    message = "Email and password are required."
                });
            }

            string email =
                request.Email.Trim().ToLowerInvariant();

            var officer = await _context.AgricultureOfficers
                .FirstOrDefaultAsync(o =>
                    o.Email.ToLower() == email &&
                    o.IsActive == true);

            if (officer == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            var passwordResult = _passwordHasher.VerifyHashedPassword(
                officer,
                officer.PasswordHash,
                request.Password);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            if (passwordResult ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                officer.PasswordHash =
                    _passwordHasher.HashPassword(
                        officer,
                        request.Password);

                await _context.SaveChangesAsync();
            }

            string token = _jwtTokenService.GenerateToken(
                officer.OfficerId,
                officer.FullName,
                "Officer");

            await _activityLogger.LogActivityAsync(
                officer.OfficerId,
                "Officer",
                "Login",
                "Officer logged into the system.");

            return Ok(new
            {
                message = "Login successful.",
                Token = token,
                officer.OfficerId,
                officer.FullName,
                officer.Email,
                officer.Phone,
                officer.District,
                officer.Designation,
                officer.IsActive
            });
        }

        // PUT: api/AgricultureOfficers/5
        // Officers can update their own profiles.
        // Admins can update any Officer profile.
        [Authorize(Roles = "Officer,Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOfficer(
            int id,
            [FromBody] UpdateOfficerRequest request)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    message = "Invalid Officer ID."
                });

            if (request == null ||
                string.IsNullOrWhiteSpace(request.FullName))
            {
                return BadRequest(new
                {
                    message = "Full name is required."
                });
            }

            if (User.IsInRole("Officer") &&
                GetCurrentOfficerId() != id)
            {
                return Forbid();
            }

            var officer = await _context.AgricultureOfficers
                .FirstOrDefaultAsync(o =>
                    o.OfficerId == id &&
                    o.IsActive == true);

            if (officer == null)
                return NotFound(new
                {
                    message = "Officer not found."
                });

            officer.FullName = request.FullName.Trim();

            officer.Phone = string.IsNullOrWhiteSpace(request.Phone)
                ? null
                : request.Phone.Trim();

            officer.District = string.IsNullOrWhiteSpace(request.District)
                ? null
                : request.District.Trim();

            officer.Designation =
                string.IsNullOrWhiteSpace(request.Designation)
                    ? null
                    : request.Designation.Trim();

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                officer.OfficerId,
                "Officer",
                "Officer Profile Updated",
                $"Officer {officer.FullName} updated their profile.");

            return Ok(new
            {
                message = "Officer updated successfully.",
                officer.OfficerId,
                officer.FullName,
                officer.Email,
                officer.Phone,
                officer.District,
                officer.Designation,
                officer.IsActive
            });
        }

        // DELETE: api/AgricultureOfficers/5
        // Only Admins can deactivate Officers.
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOfficer(int id)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    message = "Invalid Officer ID."
                });

            var officer = await _context.AgricultureOfficers
                .FirstOrDefaultAsync(o => o.OfficerId == id);

            if (officer == null)
                return NotFound(new
                {
                    message = "Officer not found."
                });

            if (officer.IsActive == false)
            {
                return BadRequest(new
                {
                    message = "Officer account is already inactive."
                });
            }

            officer.IsActive = false;

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                officer.OfficerId,
                "Officer",
                "Officer Deactivated",
                $"Officer {officer.FullName} was deactivated.");

            return Ok(new
            {
                message = "Officer deactivated successfully."
            });
        }
    }
}
