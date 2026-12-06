
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Security.Claims;

using AgriConnect.AdminService.Data;
using AgriConnect.AdminService.DTOs;
using AgriConnect.AdminService.Models;
using AgriConnect.AdminService.Services;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.AdminService.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class UserManagementController : ControllerBase
    {
        private readonly AdminDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ActivityLogger _activityLogger;

        public UserManagementController(
            AdminDbContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ActivityLogger activityLogger)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _activityLogger = activityLogger;
        }

        // Get the authenticated Admin ID from JWT.
        private int? GetCurrentAdminId()
        {
            string? id = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(id, out int adminId) && adminId > 0)
            {
                return adminId;
            }

            return null;
        }

        // Create an HTTP client and forward the Admin JWT.
        private HttpClient CreateAuthorizedClient(Uri baseUri)
        {
            var client = _httpClientFactory.CreateClient();

            client.BaseAddress = baseUri;

            string authorization =
                Request.Headers.Authorization.ToString();

            if (!string.IsNullOrWhiteSpace(authorization))
            {
                client.DefaultRequestHeaders.TryAddWithoutValidation(
                    "Authorization",
                    authorization);
            }

            return client;
        }

        // GET: api/UserManagement
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _context.UserManagement
                .AsNoTracking()
                .OrderByDescending(x => x.RegistrationDate)
                .ToListAsync();

            return Ok(users);
        }

        // GET: api/UserManagement/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    message = "Invalid user management ID."
                });

            var user = await _context.UserManagement
                .FindAsync(id);

            if (user == null)
                return NotFound(new
                {
                    message = "User record not found."
                });

            return Ok(user);
        }

        // GET: api/UserManagement/user/5
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserByUserId(int userId)
        {
            if (userId <= 0)
                return BadRequest(new
                {
                    message = "Invalid user ID."
                });

            var user = await _context.UserManagement
                .FirstOrDefaultAsync(x => x.UserId == userId);

            if (user == null)
                return NotFound(new
                {
                    message = "User record not found."
                });

            return Ok(user);
        }

        // POST: api/UserManagement
        // Admin creates a real account through the selected role API.
        [HttpPost]
        public async Task<IActionResult> CreateUser(
            [FromBody] AdminCreateAccountRequest request)
        {
            if (request == null)
                return BadRequest(new
                {
                    message = "Account details are required."
                });

            if (string.IsNullOrWhiteSpace(request.UserRole))
                return BadRequest(new
                {
                    message = "User role is required."
                });

            if (string.IsNullOrWhiteSpace(request.Email))
                return BadRequest(new
                {
                    message = "Email is required."
                });

            if (string.IsNullOrWhiteSpace(request.Password) ||
                request.Password.Length < 8)
            {
                return BadRequest(new
                {
                    message = "Password must contain at least 8 characters."
                });
            }

            string role = request.UserRole.Trim();
            string email = request.Email.Trim().ToLowerInvariant();

            var existingUser = await _context.UserManagement
                .AnyAsync(x => x.Email.ToLower() == email);

            if (existingUser)
            {
                return Conflict(new
                {
                    message = "An account with this email already exists in User Management."
                });
            }

            string? apiUrl = null;
            string endpoint = "";
            string idProperty = "";
            string displayName = "";
            object payload;

            switch (role.ToLowerInvariant())
            {
                case "farmer":

                    if (string.IsNullOrWhiteSpace(request.FullName))
                        return BadRequest(new
                        {
                            message = "Farmer full name is required."
                        });

                    if (request.FullName.Trim().Length > 100)
                        return BadRequest(new
                        {
                            message = "Farmer full name cannot exceed 100 characters."
                        });

                    apiUrl = _configuration["ApiSettings:FarmerApi"];
                    endpoint = "api/Farmers";
                    idProperty = "farmerId";
                    displayName = request.FullName.Trim();

                    payload = new
                    {
                        FullName = displayName,
                        Email = email,
                        Password = request.Password,
                        Phone = request.Phone?.Trim(),
                        Address = request.Address?.Trim(),
                        District = request.District?.Trim()
                    };

                    role = "Farmer";
                    break;

                case "supplier":

                    if (string.IsNullOrWhiteSpace(request.CompanyName))
                        return BadRequest(new
                        {
                            message = "Supplier company name is required."
                        });

                    if (string.IsNullOrWhiteSpace(request.ContactPerson))
                        return BadRequest(new
                        {
                            message = "Supplier contact person is required."
                        });

                    if (request.CompanyName.Trim().Length > 100 ||
                        request.ContactPerson.Trim().Length > 100)
                    {
                        return BadRequest(new
                        {
                            message = "Supplier company name and contact person cannot exceed 100 characters."
                        });
                    }

                    apiUrl = _configuration["ApiSettings:SupplierApi"];
                    endpoint = "api/Suppliers";
                    idProperty = "supplierId";
                    displayName = request.ContactPerson.Trim();

                    payload = new
                    {
                        CompanyName = request.CompanyName.Trim(),
                        ContactPerson = displayName,
                        Email = email,
                        Password = request.Password,
                        Phone = request.Phone?.Trim(),
                        Address = request.Address?.Trim(),
                        District = request.District?.Trim()
                    };

                    role = "Supplier";
                    break;

                case "officer":

                    if (string.IsNullOrWhiteSpace(request.FullName))
                        return BadRequest(new
                        {
                            message = "Officer full name is required."
                        });

                    if (string.IsNullOrWhiteSpace(request.Designation))
                        return BadRequest(new
                        {
                            message = "Officer designation is required."
                        });

                    if (request.FullName.Trim().Length > 50 ||
                        email.Length > 50 ||
                        (request.Phone?.Length ?? 0) > 10 ||
                        (request.District?.Length ?? 0) > 50 ||
                        request.Designation.Trim().Length > 50)
                    {
                        return BadRequest(new
                        {
                            message = "One or more Officer details exceed the allowed length."
                        });
                    }

                    apiUrl = _configuration["ApiSettings:OfficerApi"];
                    endpoint = "api/AgricultureOfficers";
                    idProperty = "officerId";
                    displayName = request.FullName.Trim();

                    payload = new
                    {
                        FullName = displayName,
                        Email = email,
                        Password = request.Password,
                        Phone = request.Phone?.Trim(),
                        District = request.District?.Trim(),
                        Designation = request.Designation.Trim()
                    };

                    role = "Officer";
                    break;

                default:

                    return BadRequest(new
                    {
                        message = "Only Farmer, Supplier and Officer accounts can be created."
                    });
            }

            if (string.IsNullOrWhiteSpace(apiUrl) ||
                !Uri.TryCreate(apiUrl, UriKind.Absolute, out var baseUri))
            {
                return StatusCode(500, new
                {
                    message = "The API URL is missing or invalid in Admin appsettings.json."
                });
            }

            try
            {
                using var client = CreateAuthorizedClient(baseUri);

                using var response = await client.PostAsJsonAsync(
                    endpoint,
                    payload);

                string responseBody =
                    await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return BadRequest(new
                    {
                        message = "The account could not be created in the role service.",
                        serviceResponse = responseBody
                    });
                }

                using var document = JsonDocument.Parse(responseBody);

                if (!document.RootElement.TryGetProperty(
                    idProperty,
                    out var idElement) ||
                    !idElement.TryGetInt32(out int newUserId))
                {
                    return StatusCode(502, new
                    {
                        message = "The role service did not return the expected account ID.",
                        serviceResponse = responseBody
                    });
                }

                var user = new UserManagement
                {
                    UserId = newUserId,
                    UserRole = role,
                    FullName = displayName,
                    Email = email,
                    RegistrationDate = DateTime.UtcNow,
                    AccountStatus = "Active"
                };

                _context.UserManagement.Add(user);

                await _context.SaveChangesAsync();

                await _activityLogger.LogActivityAsync(
                    GetCurrentAdminId(),
                    "Admin",
                    "User Account Creation",
                    $"Admin created a {user.UserRole} account for {user.FullName}."
                );

                return CreatedAtAction(
                    nameof(GetUser),
                    new { id = user.UserManagementId },
                    user
                );
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    message = "Unable to connect to the role service."
                });
            }
            catch (JsonException)
            {
                return StatusCode(502, new
                {
                    message = "The role service returned an invalid response."
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, new
                {
                    message = "The role account was created, but the Admin record could not be saved."
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    message = "The role service request timed out."
                });
            }
        }

        // PUT: api/UserManagement/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(
            int id,
            [FromBody] UpdateUserManagementRequest request)
        {
            if (request == null)
                return BadRequest(new
                {
                    message = "Update details are required."
                });

            var user = await _context.UserManagement.FindAsync(id);

            if (user == null)
                return NotFound(new
                {
                    message = "User record not found."
                });

            if (string.IsNullOrWhiteSpace(request.UserRole) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.FullName))
            {
                return BadRequest(new
                {
                    message = "User role, name and email are required."
                });
            }

            string requestedRole = request.UserRole.Trim();
            string requestedEmail = request.Email.Trim();

            if (!string.Equals(
                user.UserRole,
                requestedRole,
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = "Changing a user's role is not supported."
                });
            }

            if (!string.Equals(
                user.FullName,
                request.FullName.Trim(),
                StringComparison.Ordinal))
            {
                return BadRequest(new
                {
                    message = "Update the user's name through the relevant role service."
                });
            }

            if (!string.Equals(
                user.Email,
                requestedEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = "Update the user's email through the relevant role service."
                });
            }

            string newStatus =
                request.AccountStatus?.Trim() ??
                user.AccountStatus ??
                "Active";

            if (newStatus.Equals(
                "Inactive",
                StringComparison.OrdinalIgnoreCase))
            {
                if (!string.Equals(
                    user.AccountStatus,
                    "Inactive",
                    StringComparison.OrdinalIgnoreCase))
                {
                    var result = await DeactivateRoleAccount(user);

                    if (!result.Success)
                    {
                        return StatusCode(
                            result.StatusCode,
                            new { message = result.Message });
                    }
                }

                user.AccountStatus = "Inactive";
            }
            else if (newStatus.Equals(
                "Active",
                StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(
                    user.AccountStatus,
                    "Inactive",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        message = "Reactivation is not supported through this endpoint."
                    });
                }

                user.AccountStatus = "Active";
            }
            else
            {
                return BadRequest(new
                {
                    message = "AccountStatus must be Active or Inactive."
                });
            }

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                GetCurrentAdminId(),
                "Admin",
                "User Account Update",
                $"Admin updated the account status to {user.AccountStatus}."
            );

            return Ok(new
            {
                message = "User account status updated successfully.",
                user
            });
        }

        // DELETE: api/UserManagement/5
        // Deactivates the real role account and keeps its history.
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.UserManagement.FindAsync(id);

            if (user == null)
                return NotFound(new
                {
                    message = "User record not found."
                });

            if (!string.Equals(
                user.AccountStatus,
                "Inactive",
                StringComparison.OrdinalIgnoreCase))
            {
                var result = await DeactivateRoleAccount(user);

                if (!result.Success)
                {
                    return StatusCode(
                        result.StatusCode,
                        new { message = result.Message });
                }
            }

            user.AccountStatus = "Inactive";

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                GetCurrentAdminId(),
                "Admin",
                "User Account Deactivation",
                $"Admin deactivated the {user.UserRole} account for {user.FullName}."
            );

            return Ok(new
            {
                message = "User account deactivated successfully.",
                user
            });
        }

        // Deactivate the real account in the relevant role API.
        private async Task<(bool Success, int StatusCode, string Message)>
            DeactivateRoleAccount(UserManagement user)
        {
            string? apiUrl;
            string endpoint;

            switch (user.UserRole.ToLowerInvariant())
            {
                case "farmer":

                    apiUrl = _configuration["ApiSettings:FarmerApi"];
                    endpoint = $"api/Farmers/{user.UserId}";
                    break;

                case "supplier":

                    apiUrl = _configuration["ApiSettings:SupplierApi"];
                    endpoint = $"api/Suppliers/{user.UserId}";
                    break;

                case "officer":

                    apiUrl = _configuration["ApiSettings:OfficerApi"];
                    endpoint = $"api/AgricultureOfficers/{user.UserId}";
                    break;

                default:

                    return (
                        false,
                        400,
                        "Unknown user role."
                    );
            }

            if (string.IsNullOrWhiteSpace(apiUrl) ||
                !Uri.TryCreate(apiUrl, UriKind.Absolute, out var baseUri))
            {
                return (
                    false,
                    500,
                    "The role service URL is missing or invalid."
                );
            }

            try
            {
                using var client = CreateAuthorizedClient(baseUri);

                using var response =
                    await client.DeleteAsync(endpoint);

                if (!response.IsSuccessStatusCode)
                {
                    string body =
                        await response.Content.ReadAsStringAsync();

                    return (
                        false,
                        502,
                        "The role service could not deactivate the account. " + body
                    );
                }

                return (
                    true,
                    200,
                    "Account deactivated."
                );
            }
            catch (HttpRequestException)
            {
                return (
                    false,
                    503,
                    "Unable to connect to the role service."
                );
            }
            catch (TaskCanceledException)
            {
                return (
                    false,
                    504,
                    "The role service request timed out."
                );
            }
        }
    }
}
