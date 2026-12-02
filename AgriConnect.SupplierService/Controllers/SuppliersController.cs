
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.DTOs;
using AgriConnect.SupplierService.Models;
using AgriConnect.SupplierService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.SupplierService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SuppliersController : ControllerBase
    {
        private readonly SupplierDbContext _context;
        private readonly PasswordHasher<Supplier> _passwordHasher;
        private readonly ActivityLogger _activityLogger;
        private readonly JwtTokenService _jwtTokenService;

        public SuppliersController(
            SupplierDbContext context,
            ActivityLogger activityLogger,
            JwtTokenService jwtTokenService)
        {
            _context = context;
            _activityLogger = activityLogger;
            _jwtTokenService = jwtTokenService;

            _passwordHasher = new PasswordHasher<Supplier>();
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

        // GET: api/Suppliers
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllSuppliers()
        {
            var suppliers = await _context.Suppliers
                .AsNoTracking()
                .Where(s => s.IsActive)
                .Select(s => new
                {
                    s.SupplierId,
                    s.CompanyName,
                    s.ContactPerson,
                    s.Email,
                    s.Phone,
                    s.Address,
                    s.District,
                    s.CreatedAt,
                    s.IsActive
                })
                .ToListAsync();

            return Ok(suppliers);
        }

        // GET: api/Suppliers/5
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetSupplierById(int id)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid supplier ID."
                });

            // Suppliers can only view their own profiles.
            if (User.IsInRole("Supplier") &&
                GetCurrentSupplierId() != id)
            {
                return Forbid();
            }

            var supplier = await _context.Suppliers
                .AsNoTracking()
                .Where(s => s.SupplierId == id && s.IsActive)
                .Select(s => new
                {
                    s.SupplierId,
                    s.CompanyName,
                    s.ContactPerson,
                    s.Email,
                    s.Phone,
                    s.Address,
                    s.District,
                    s.CreatedAt,
                    s.IsActive
                })
                .FirstOrDefaultAsync();

            if (supplier == null)
            {
                return NotFound(new
                {
                    Message = "Supplier not found."
                });
            }

            return Ok(supplier);
        }

        // POST: api/Suppliers
        // POST: api/Suppliers/register
        // Public Supplier registration.
        [AllowAnonymous]
        [HttpPost]
        [HttpPost("register")]
        public async Task<IActionResult> RegisterSupplier(
            [FromBody] RegisterSupplierRequest request)
        {
            if (request == null)
                return BadRequest(new
                {
                    Message = "Registration details are required."
                });

            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password) ||
                string.IsNullOrWhiteSpace(request.CompanyName) ||
                string.IsNullOrWhiteSpace(request.ContactPerson))
            {
                return BadRequest(new
                {
                    Message = "Company name, contact person, email and password are required."
                });
            }

            string email = request.Email.Trim().ToLowerInvariant();

            bool emailExists = await _context.Suppliers
                .AnyAsync(s => s.Email.ToLower() == email);

            if (emailExists)
            {
                return Conflict(new
                {
                    Message = "An account with this email already exists."
                });
            }

            var supplier = new Supplier
            {
                CompanyName = request.CompanyName.Trim(),
                ContactPerson = request.ContactPerson.Trim(),
                Email = email,
                Phone = request.Phone?.Trim(),
                Address = request.Address?.Trim(),
                District = request.District?.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            supplier.PasswordHash = _passwordHasher.HashPassword(
                supplier,
                request.Password);

            _context.Suppliers.Add(supplier);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Supplier registered successfully.",
                supplier.SupplierId,
                supplier.CompanyName,
                supplier.ContactPerson,
                supplier.Email,
                supplier.Phone,
                supplier.Address,
                supplier.District,
                supplier.CreatedAt,
                supplier.IsActive
            });
        }

        // POST: api/Suppliers/login
        // Public Supplier login.
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> LoginSupplier(
            [FromBody] LoginSupplierRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new
                {
                    Message = "Email and password are required."
                });
            }

            string email = request.Email.Trim().ToLowerInvariant();

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.Email.ToLower() == email);

            if (supplier == null || !supplier.IsActive)
            {
                return Unauthorized(new
                {
                    Message = "Invalid email or password."
                });
            }

            var passwordResult = _passwordHasher.VerifyHashedPassword(
                supplier,
                supplier.PasswordHash,
                request.Password);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    Message = "Invalid email or password."
                });
            }

            // Update password hash if a stronger format is needed.
            if (passwordResult ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                supplier.PasswordHash =
                    _passwordHasher.HashPassword(
                        supplier,
                        request.Password);

                await _context.SaveChangesAsync();
            }

            // Generate JWT token.
            string token = _jwtTokenService.GenerateToken(
                supplier.SupplierId,
                supplier.CompanyName,
                "Supplier");

            await _activityLogger.LogActivityAsync(
                supplier.SupplierId,
                "Supplier",
                "Login",
                "Supplier logged into the system.");

            return Ok(new
            {
                Message = "Login successful.",
                Token = token,
                supplier.SupplierId,
                supplier.CompanyName,
                supplier.ContactPerson,
                supplier.Email,
                supplier.Phone,
                supplier.Address,
                supplier.District,
                supplier.IsActive
            });
        }

        // PUT: api/Suppliers/5
        // Suppliers can update only their own profiles.
        [Authorize(Roles = "Supplier")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSupplier(
            int id,
            [FromBody] UpdateSupplierRequest request)
        {
            int? supplierId = GetCurrentSupplierId();

            if (supplierId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid supplier ID."
                });

            if (id != supplierId.Value)
                return Forbid();

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == supplierId.Value &&
                    s.IsActive);

            if (supplier == null)
            {
                return NotFound(new
                {
                    Message = "Supplier not found."
                });
            }

            supplier.CompanyName = request.CompanyName.Trim();
            supplier.ContactPerson = request.ContactPerson.Trim();
            supplier.Phone = request.Phone?.Trim();
            supplier.Address = request.Address?.Trim();
            supplier.District = request.District?.Trim();

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                supplier.SupplierId,
                "Supplier",
                "Profile Update",
                "Supplier updated their profile.");

            return Ok(new
            {
                Message = "Supplier profile updated successfully.",
                supplier.SupplierId,
                supplier.CompanyName,
                supplier.ContactPerson,
                supplier.Email,
                supplier.Phone,
                supplier.Address,
                supplier.District,
                supplier.IsActive
            });
        }

        // DELETE: api/Suppliers/5
        // Only Admins can deactivate Supplier accounts.
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeactivateSupplier(int id)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid supplier ID."
                });

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == id);

            if (supplier == null)
            {
                return NotFound(new
                {
                    Message = "Supplier not found."
                });
            }

            if (!supplier.IsActive)
            {
                return BadRequest(new
                {
                    Message = "Supplier account is already inactive."
                });
            }

            supplier.IsActive = false;

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                supplier.SupplierId,
                "Supplier",
                "Account Deactivation",
                "Supplier account was deactivated.");

            return Ok(new
            {
                Message = "Supplier account deactivated successfully."
            });
        }
    }
}
