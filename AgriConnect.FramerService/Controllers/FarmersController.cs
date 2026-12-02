
using AgriConnect.FramerService.Data;
using AgriConnect.FramerService.Models;
using AgriConnect.FramerService.DTOs;
using AgriConnect.FramerService.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace AgriConnect.FramerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FarmersController : ControllerBase
    {
        private readonly FarmerDbContext _context;
        private readonly PasswordHasher<Farmer> _passwordHasher;
        private readonly ActivityLogger _activityLogger;
        private readonly JwtTokenService _jwtTokenService;

        public FarmersController(
            FarmerDbContext context,
            ActivityLogger activityLogger,
            JwtTokenService jwtTokenService)
        {
            _context = context;
            _activityLogger = activityLogger;
            _jwtTokenService = jwtTokenService;

            _passwordHasher = new PasswordHasher<Farmer>();
        }

        // Get authenticated Farmer ID from JWT.
        private int? GetCurrentUserId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id) && id > 0)
                return id;

            return null;
        }

        // GET: api/Farmers
        // Only Officers and Admins can view all farmers.
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetFarmers()
        {
            var farmers = await _context.Farmers
                .AsNoTracking()
                .Where(f => f.IsActive)
                .Select(f => new
                {
                    f.FarmerId,
                    f.FullName,
                    f.Email,
                    f.Phone,
                    f.Address,
                    f.District,
                    f.CreatedAt,
                    f.IsActive
                })
                .ToListAsync();

            return Ok(farmers);
        }

        // GET: api/Farmers/5
        // Farmers can view only their own profile.
        [Authorize(Roles = "Farmer,Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetFarmer(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid farmer ID.");

            if (User.IsInRole("Farmer") &&
                GetCurrentUserId() != id)
            {
                return Forbid();
            }

            var farmer = await _context.Farmers
                .AsNoTracking()
                .Where(f => f.FarmerId == id && f.IsActive)
                .Select(f => new
                {
                    f.FarmerId,
                    f.FullName,
                    f.Email,
                    f.Phone,
                    f.Address,
                    f.District,
                    f.CreatedAt,
                    f.IsActive
                })
                .FirstOrDefaultAsync();

            if (farmer == null)
                return NotFound("Farmer not found.");

            return Ok(farmer);
        }

        // POST: api/Farmers
        // Public registration endpoint.
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> RegisterFarmer(
            [FromBody] RegisterFarmerRequest request)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            bool emailExists = await _context.Farmers
                .AnyAsync(f =>
                    f.Email.ToLower() == email);

            if (emailExists)
            {
                return Conflict(new
                {
                    Message = "Email already registered."
                });
            }

            var farmer = new Farmer
            {
                FullName = request.FullName.Trim(),
                Email = email,
                Phone = request.Phone?.Trim(),
                Address = request.Address?.Trim(),
                District = request.District?.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            farmer.PasswordHash = _passwordHasher.HashPassword(
                farmer,
                request.Password);

            _context.Farmers.Add(farmer);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                farmer.FarmerId,
                "Farmer",
                "Registration",
                "Farmer registered a new account.");

            return CreatedAtAction(
                nameof(GetFarmer),
                new { id = farmer.FarmerId },
                new
                {
                    farmer.FarmerId,
                    farmer.FullName,
                    farmer.Email,
                    farmer.Phone,
                    farmer.Address,
                    farmer.District,
                    farmer.CreatedAt,
                    farmer.IsActive
                });
        }

        // POST: api/Farmers/login
        // Public login endpoint.
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> LoginFarmer(
            [FromBody] LoginFarmerRequest request)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            var farmer = await _context.Farmers
                .FirstOrDefaultAsync(f =>
                    f.Email.ToLower() == email);

            if (farmer == null || !farmer.IsActive)
            {
                return Unauthorized(
                    "Invalid email or password.");
            }

            var result = _passwordHasher.VerifyHashedPassword(
                farmer,
                farmer.PasswordHash,
                request.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(
                    "Invalid email or password.");
            }

            // Update old password hashes when required.
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                farmer.PasswordHash =
                    _passwordHasher.HashPassword(
                        farmer,
                        request.Password);

                await _context.SaveChangesAsync();
            }

            await _activityLogger.LogActivityAsync(
                farmer.FarmerId,
                "Farmer",
                "Login",
                "Farmer logged into the system.");

            string token = _jwtTokenService.GenerateToken(
                farmer.FarmerId,
                farmer.FullName,
                "Farmer");

            return Ok(new
            {
                Message = "Login successful.",
                Token = token,
                farmer.FarmerId,
                farmer.FullName,
                farmer.Email,
                farmer.Phone,
                farmer.Address,
                farmer.District
            });
        }

        // PUT: api/Farmers/5
        // Farmers can update only their own profiles.
        [Authorize(Roles = "Farmer")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateFarmer(
            int id,
            [FromBody] UpdateFarmerRequest request)
        {
            int? currentFarmerId = GetCurrentUserId();

            if (currentFarmerId == null)
                return Forbid();

            if (id != currentFarmerId.Value)
                return Forbid();

            var farmer = await _context.Farmers
                .FirstOrDefaultAsync(f =>
                    f.FarmerId == currentFarmerId.Value &&
                    f.IsActive);

            if (farmer == null)
                return NotFound("Farmer not found.");

            farmer.FullName = request.FullName.Trim();
            farmer.Phone = request.Phone?.Trim();
            farmer.Address = request.Address?.Trim();
            farmer.District = request.District?.Trim();

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                farmer.FarmerId,
                "Farmer",
                "Profile Update",
                "Farmer updated their profile details.");

            return Ok(new
            {
                Message = "Farmer details updated successfully.",
                farmer.FarmerId,
                farmer.FullName,
                farmer.Email,
                farmer.Phone,
                farmer.Address,
                farmer.District
            });
        }

        // DELETE: api/Farmers/5
        // Only Admins can deactivate farmer accounts.
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFarmer(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid farmer ID.");

            var farmer = await _context.Farmers
                .FirstOrDefaultAsync(f =>
                    f.FarmerId == id);

            if (farmer == null)
                return NotFound("Farmer not found.");

            if (!farmer.IsActive)
            {
                return BadRequest(
                    "Farmer account is already inactive.");
            }

            farmer.IsActive = false;

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                farmer.FarmerId,
                "Farmer",
                "Account Deactivation",
                "Farmer account was deactivated.");

            return Ok(
                "Farmer account deactivated successfully.");
        }
    }
}
