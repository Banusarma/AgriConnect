
using AgriConnect.AdminService.Data;
using AgriConnect.AdminService.DTOs;
using AgriConnect.AdminService.Models;
using AgriConnect.AdminService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.AdminService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdministratorsController : ControllerBase
    {
        private readonly AdminDbContext _context;
        private readonly PasswordHasher<Administrator> _passwordHasher;
        private readonly ActivityLogger _activityLogger;
        private readonly JwtTokenService _jwtTokenService;

        public AdministratorsController(
            AdminDbContext context,
            ActivityLogger activityLogger,
            JwtTokenService jwtTokenService)
        {
            _context = context;
            _activityLogger = activityLogger;
            _jwtTokenService = jwtTokenService;
            _passwordHasher = new PasswordHasher<Administrator>();
        }

        private int? GetCurrentAdminId()
        {
            if (int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int adminId) && adminId > 0)
            {
                return adminId;
            }

            return null;
        }

        // GET: api/Administrators
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllAdministrators()
        {
            var administrators = await _context.Administrators
                .AsNoTracking()
                .Where(x => x.IsActive == true)
                .Select(x => new
                {
                    x.AdminId,
                    x.FullName,
                    x.Email,
                    x.Phone,
                    x.CreatedAt,
                    x.IsActive
                })
                .ToListAsync();

            return Ok(administrators);
        }

        // GET: api/Administrators/5
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetAdministrator(int id)
        {
            if (id <= 0)
                return BadRequest(new { message = "Invalid administrator ID." });

            var admin = await _context.Administrators
                .AsNoTracking()
                .Where(x => x.AdminId == id && x.IsActive == true)
                .Select(x => new
                {
                    x.AdminId,
                    x.FullName,
                    x.Email,
                    x.Phone,
                    x.CreatedAt,
                    x.IsActive
                })
                .FirstOrDefaultAsync();

            if (admin == null)
                return NotFound(new { message = "Administrator not found." });

            return Ok(admin);
        }

        // POST: api/Administrators/register
        // Only an existing Admin can register another Admin.
        [Authorize(Roles = "Admin")]
        [HttpPost("register")]
        public async Task<IActionResult> RegisterAdministrator(
            [FromBody] RegisterAdminRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.FullName) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new
                {
                    message = "Full name, email and password are required."
                });
            }

            if (request.Password.Length < 8)
            {
                return BadRequest(new
                {
                    message = "Password must contain at least 8 characters."
                });
            }

            string email = request.Email.Trim().ToLowerInvariant();

            bool emailExists = await _context.Administrators
                .AnyAsync(x => x.Email.ToLower() == email);

            if (emailExists)
            {
                return Conflict(new
                {
                    message = "An administrator with this email already exists."
                });
            }

            var admin = new Administrator
            {
                FullName = request.FullName.Trim(),
                Email = email,
                Phone = request.Phone?.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            admin.PasswordHash =
                _passwordHasher.HashPassword(admin, request.Password);

            _context.Administrators.Add(admin);
            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                GetCurrentAdminId(),
                "Admin",
                "Admin Registration",
                $"Administrator account {admin.AdminId} was registered.");

            return CreatedAtAction(
                nameof(GetAdministrator),
                new { id = admin.AdminId },
                new
                {
                    admin.AdminId,
                    admin.FullName,
                    admin.Email,
                    admin.Phone,
                    admin.CreatedAt,
                    admin.IsActive
                });
        }

        // POST: api/Administrators/login
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> LoginAdministrator(
            [FromBody] LoginAdminRequest request)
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

            string email = request.Email.Trim().ToLowerInvariant();

            var admin = await _context.Administrators
                .FirstOrDefaultAsync(x => x.Email.ToLower() == email);

            if (admin == null || admin.IsActive != true)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            var result = _passwordHasher.VerifyHashedPassword(
                admin,
                admin.PasswordHash,
                request.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            string token = _jwtTokenService.GenerateToken(
                admin.AdminId,
                admin.FullName,
                "Admin");

            await _activityLogger.LogActivityAsync(
                admin.AdminId,
                "Admin",
                "Admin Login",
                "Administrator logged in.");

            return Ok(new
            {
                message = "Login successful.",
                Token = token,
                admin.AdminId,
                admin.FullName,
                admin.Email,
                admin.Phone
            });
        }

        // PUT: api/Administrators/5
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAdministrator(
            int id,
            [FromBody] UpdateAdminRequest request)
        {
            if (id <= 0)
                return BadRequest(new { message = "Invalid administrator ID." });

            if (request == null || string.IsNullOrWhiteSpace(request.FullName))
            {
                return BadRequest(new
                {
                    message = "Administrator full name is required."
                });
            }

            var admin = await _context.Administrators
                .FirstOrDefaultAsync(x => x.AdminId == id);

            if (admin == null)
                return NotFound(new { message = "Administrator not found." });

            if (admin.IsActive != true)
            {
                return BadRequest(new
                {
                    message = "Inactive administrator accounts cannot be updated."
                });
            }

            admin.FullName = request.FullName.Trim();
            admin.Phone = request.Phone?.Trim();

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                GetCurrentAdminId(),
                "Admin",
                "Admin Profile Update",
                $"Administrator account {id} was updated.");

            return Ok(new
            {
                message = "Administrator updated successfully.",
                admin.AdminId,
                admin.FullName,
                admin.Email,
                admin.Phone
            });
        }

        // DELETE: api/Administrators/5
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAdministrator(int id)
        {
            if (id <= 0)
                return BadRequest(new { message = "Invalid administrator ID." });

            int? currentAdminId = GetCurrentAdminId();

            if (currentAdminId == id)
            {
                return BadRequest(new
                {
                    message = "You cannot deactivate your own administrator account."
                });
            }

            var admin = await _context.Administrators.FindAsync(id);

            if (admin == null)
                return NotFound(new { message = "Administrator not found." });

            if (admin.IsActive != true)
            {
                return BadRequest(new
                {
                    message = "This administrator account is already inactive."
                });
            }

            admin.IsActive = false;
            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                currentAdminId,
                "Admin",
                "Admin Account Deactivation",
                $"Administrator account {id} was deactivated.");

            return Ok(new
            {
                message = "Administrator deactivated successfully."
            });
        }
    }
}
