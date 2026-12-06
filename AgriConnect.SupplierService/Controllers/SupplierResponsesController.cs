
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.DTOs;
using AgriConnect.SupplierService.Models;
using AgriConnect.SupplierService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;

namespace AgriConnect.SupplierService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SupplierResponsesController : ControllerBase
    {
        private readonly SupplierDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ActivityLogger _activityLogger;

        public SupplierResponsesController(
            SupplierDbContext context,
            IHttpClientFactory httpClientFactory,
            ActivityLogger activityLogger)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _activityLogger = activityLogger;
        }

        // Get authenticated Supplier ID from JWT.
        private int? GetCurrentUserId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id) && id > 0)
                return id;

            return null;
        }

        // Forward the current JWT to Farmer Service.
        private HttpRequestMessage CreateFarmerRequest(
            HttpMethod method,
            string endpoint)
        {
            var message = new HttpRequestMessage(
                method,
                endpoint);

            string authorization =
                Request.Headers.Authorization.ToString();

            if (!string.IsNullOrWhiteSpace(authorization))
            {
                message.Headers.TryAddWithoutValidation(
                    "Authorization",
                    authorization);
            }

            return message;
        }

        // Confirm that the authenticated Farmer owns a request.
        private async Task<IActionResult?> EnsureFarmerOwnsRequestAsync(
            int requestId)
        {
            try
            {
                var client =
                    _httpClientFactory.CreateClient("FarmerApi");

                using var httpRequest = CreateFarmerRequest(
                    HttpMethod.Get,
                    $"api/SupplyRequests/{requestId}");

                using var response =
                    await client.SendAsync(httpRequest);

                if (response.IsSuccessStatusCode)
                    return null;

                if (response.StatusCode == HttpStatusCode.NotFound)
                    return NotFound("Supply request not found.");

                if (response.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return Unauthorized();

                return StatusCode(
                    503,
                    "Unable to verify Farmer supply request ownership.");
            }
            catch (HttpRequestException)
            {
                return StatusCode(
                    503,
                    "Farmer API is currently unavailable.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Farmer API request timed out.");
            }
        }

        // POST: api/SupplierResponses
        // Only Suppliers can submit quotations.
        [Authorize(Roles = "Supplier")]
        [HttpPost]
        public async Task<IActionResult> CreateSupplierResponse(
            [FromBody] CreateSupplierResponseRequest request)
        {
            int? supplierId = GetCurrentUserId();

            if (supplierId == null)
                return Forbid();

            if (request.SupplierId != supplierId.Value)
                return Forbid();

            if (request.RequestId <= 0)
                return BadRequest("Invalid supply request ID.");

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == supplierId.Value &&
                    s.IsActive);

            if (supplier == null)
            {
                return NotFound(new
                {
                    Message = "Active supplier not found."
                });
            }

            if (string.IsNullOrWhiteSpace(supplier.District))
            {
                return BadRequest(new
                {
                    Message = "Supplier district is not available."
                });
            }

            // Retrieve Farmer supply request.
            FarmerSupplyRequestData? farmerRequest;

            try
            {
                var client =
                    _httpClientFactory.CreateClient("FarmerApi");

                using var httpRequest = CreateFarmerRequest(
                    HttpMethod.Get,
                    $"api/SupplyRequests/{request.RequestId}");

                using var response =
                    await client.SendAsync(httpRequest);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return NotFound(new
                    {
                        Message = "Farmer supply request not found."
                    });
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return Unauthorized();

                if (response.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(
                        503,
                        new
                        {
                            Message = "Unable to retrieve the Farmer supply request."
                        });
                }

                farmerRequest =
                    await response.Content
                        .ReadFromJsonAsync<FarmerSupplyRequestData>();
            }
            catch (HttpRequestException)
            {
                return StatusCode(
                    503,
                    "Farmer API is currently unavailable.");
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "Farmer API returned an invalid response.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Farmer API request timed out.");
            }

            if (farmerRequest == null ||
                string.IsNullOrWhiteSpace(farmerRequest.District))
            {
                return BadRequest(new
                {
                    Message = "Farmer request district is missing."
                });
            }

            // Compare supplier and farmer districts.
            bool sameDistrict = string.Equals(
                supplier.District.Trim(),
                farmerRequest.District.Trim(),
                StringComparison.OrdinalIgnoreCase);

            if (!sameDistrict)
            {
                return BadRequest(new
                {
                    Message = "Supplier and farmer must be in the same district."
                });
            }

            // Multiple quotations from the same supplier
            // are allowed for the same supply request.
            var supplierResponse = new SupplierResponse
            {
                SupplierId = supplier.SupplierId,
                RequestId = request.RequestId,
                OfferedPrice = request.OfferedPrice,
                AvailableQuantity = request.AvailableQuantity,
                EstimatedDeliveryDays = request.EstimatedDeliveryDays,
                DeliveryCharge = request.DeliveryCharge,
                ResponseMessage = request.ResponseMessage?.Trim(),
                ResponseStatus = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _context.SupplierResponses.Add(supplierResponse);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                supplier.SupplierId,
                "Supplier",
                "Quotation Submission",
                $"Supplier submitted a quotation for request {supplierResponse.RequestId}.");

            return CreatedAtAction(
                nameof(GetSupplierResponseById),
                new { id = supplierResponse.ResponseId },
                new
                {
                    Message = "Supplier response submitted successfully.",
                    supplierResponse.ResponseId,
                    supplierResponse.SupplierId,
                    supplierResponse.RequestId,
                    supplierResponse.OfferedPrice,
                    supplierResponse.AvailableQuantity,
                    supplierResponse.EstimatedDeliveryDays,
                    supplierResponse.DeliveryCharge,
                    supplierResponse.ResponseMessage,
                    supplierResponse.ResponseStatus,
                    supplierResponse.CreatedAt
                });
        }

        // GET: api/SupplierResponses
        // Only Officers and Admins can view all quotations.
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllSupplierResponses()
        {
            var responses = await _context.SupplierResponses
                .AsNoTracking()
                .Select(r => new
                {
                    r.ResponseId,
                    r.SupplierId,
                    r.RequestId,
                    r.OfferedPrice,
                    r.AvailableQuantity,
                    r.EstimatedDeliveryDays,
                    r.DeliveryCharge,
                    r.ResponseMessage,
                    r.ResponseStatus,
                    r.CreatedAt
                })
                .ToListAsync();

            return Ok(responses);
        }

        // GET: api/SupplierResponses/supplier/5
        // Suppliers can only view their own quotations.
        [Authorize(Roles = "Supplier,Officer,Admin")]
        [HttpGet("supplier/{supplierId}")]
        public async Task<IActionResult> GetResponsesBySupplier(
            int supplierId)
        {
            if (supplierId <= 0)
                return BadRequest(new
                {
                    Message = "Invalid supplier ID."
                });

            if (User.IsInRole("Supplier") &&
                GetCurrentUserId() != supplierId)
            {
                return Forbid();
            }

            bool supplierExists = await _context.Suppliers
                .AnyAsync(s => s.SupplierId == supplierId);

            if (!supplierExists)
            {
                return NotFound(new
                {
                    Message = "Supplier not found."
                });
            }

            var responses = await _context.SupplierResponses
                .AsNoTracking()
                .Where(r => r.SupplierId == supplierId)
                .Select(r => new
                {
                    r.ResponseId,
                    r.SupplierId,
                    r.RequestId,
                    r.OfferedPrice,
                    r.AvailableQuantity,
                    r.EstimatedDeliveryDays,
                    r.DeliveryCharge,
                    r.ResponseMessage,
                    r.ResponseStatus,
                    r.CreatedAt
                })
                .ToListAsync();

            return Ok(responses);
        }

        // GET: api/SupplierResponses/5
        // Farmers can retrieve quotations only for their own requests.
        [Authorize(Roles = "Supplier,Farmer,Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetSupplierResponseById(int id)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid response ID."
                });

            var response = await _context.SupplierResponses
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.ResponseId == id);

            if (response == null)
            {
                return NotFound(new
                {
                    Message = "Supplier response not found."
                });
            }

            if (User.IsInRole("Supplier") &&
                GetCurrentUserId() != response.SupplierId)
            {
                return Forbid();
            }

            if (User.IsInRole("Farmer"))
            {
                var accessResult =
                    await EnsureFarmerOwnsRequestAsync(response.RequestId);

                if (accessResult != null)
                    return accessResult;
            }

            return Ok(new
            {
                response.ResponseId,
                response.SupplierId,
                response.RequestId,
                response.OfferedPrice,
                response.AvailableQuantity,
                response.EstimatedDeliveryDays,
                response.DeliveryCharge,
                response.ResponseMessage,
                response.ResponseStatus,
                response.CreatedAt
            });
        }

        // GET: api/SupplierResponses/request/5
        // Farmers can view quotations for their own requests.
        [Authorize(Roles = "Farmer,Officer,Admin")]
        [HttpGet("request/{requestId}")]
        public async Task<IActionResult> GetResponsesByRequest(
            int requestId)
        {
            if (requestId <= 0)
                return BadRequest(new
                {
                    Message = "Invalid request ID."
                });

            if (User.IsInRole("Farmer"))
            {
                var accessResult =
                    await EnsureFarmerOwnsRequestAsync(requestId);

                if (accessResult != null)
                    return accessResult;
            }

            var responses = await _context.SupplierResponses
                .AsNoTracking()
                .Where(r => r.RequestId == requestId)
                .OrderBy(r => r.OfferedPrice)
                .Select(r => new
                {
                    r.ResponseId,
                    r.SupplierId,
                    r.RequestId,
                    r.OfferedPrice,
                    r.AvailableQuantity,
                    r.EstimatedDeliveryDays,
                    r.DeliveryCharge,
                    r.ResponseMessage,
                    r.ResponseStatus,
                    r.CreatedAt
                })
                .ToListAsync();

            return Ok(responses);
        }

        

        // PUT: api/SupplierResponses/5/status
        // Only Officer Service and Admin can change quotation status.
        [Authorize(Roles = "OfficerService,Admin")]
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateSupplierResponseStatus(
            int id,
            [FromBody] UpdateSupplierResponseStatusRequest request)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid response ID."
                });

            if (request == null ||
                string.IsNullOrWhiteSpace(request.ResponseStatus))
            {
                return BadRequest(new
                {
                    Message = "Response status is required."
                });
            }

            string requestedStatus = request.ResponseStatus.Trim();

            string? status = new[]
            {
        "Pending",
        "Verified",
        "Rejected"
    }.FirstOrDefault(s =>
        s.Equals(
            requestedStatus,
            StringComparison.OrdinalIgnoreCase));

            if (status == null)
            {
                return BadRequest(new
                {
                    Message = "Invalid status. Use Pending, Verified or Rejected."
                });
            }

            var supplierResponse = await _context.SupplierResponses
                .FirstOrDefaultAsync(r => r.ResponseId == id);

            if (supplierResponse == null)
            {
                return NotFound(new
                {
                    Message = "Supplier response not found."
                });
            }

            string oldStatus = supplierResponse.ResponseStatus;

            supplierResponse.ResponseStatus = status;

            await _context.SaveChangesAsync();

            int? actorId = null;

            if (int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int parsedId) && parsedId > 0)
            {
                actorId = parsedId;
            }

            string currentRole =
                User.FindFirstValue(ClaimTypes.Role) ?? "Unknown";

            await _activityLogger.LogActivityAsync(
                actorId,
                currentRole,
                "Quotation Status Update",
                $"Quotation {supplierResponse.ResponseId} status changed from {oldStatus} to {status}.");

            return Ok(new
            {
                Message = "Supplier response status updated successfully.",
                supplierResponse.ResponseId,
                OldStatus = oldStatus,
                supplierResponse.ResponseStatus
            });
        }


        // PUT: api/SupplierResponses/5
        // Only the owning Supplier can update pending quotations.
        [Authorize(Roles = "Supplier")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSupplierResponse(
            int id,
            [FromBody] UpdateSupplierResponseRequest request)
        {
            int? supplierId = GetCurrentUserId();

            if (supplierId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid response ID."
                });

            var supplierResponse = await _context.SupplierResponses
                .FirstOrDefaultAsync(r => r.ResponseId == id);

            if (supplierResponse == null)
            {
                return NotFound(new
                {
                    Message = "Supplier response not found."
                });
            }

            if (supplierResponse.SupplierId != supplierId.Value)
                return Forbid();

            bool supplierIsActive = await _context.Suppliers
                .AnyAsync(s =>
                    s.SupplierId == supplierId.Value &&
                    s.IsActive);

            if (!supplierIsActive)
                return Forbid();

            if (!string.Equals(
                supplierResponse.ResponseStatus,
                "Pending",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    Message = "Only pending responses can be updated."
                });
            }

            supplierResponse.OfferedPrice = request.OfferedPrice;
            supplierResponse.AvailableQuantity = request.AvailableQuantity;
            supplierResponse.EstimatedDeliveryDays =
                request.EstimatedDeliveryDays;
            supplierResponse.DeliveryCharge = request.DeliveryCharge;
            supplierResponse.ResponseMessage =
                request.ResponseMessage?.Trim();

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                supplierId.Value,
                "Supplier",
                "Quotation Update",
                $"Supplier updated quotation {supplierResponse.ResponseId}.");

            return Ok(new
            {
                Message = "Supplier response updated successfully.",
                supplierResponse.ResponseId,
                supplierResponse.SupplierId,
                supplierResponse.RequestId,
                supplierResponse.OfferedPrice,
                supplierResponse.AvailableQuantity,
                supplierResponse.EstimatedDeliveryDays,
                supplierResponse.DeliveryCharge,
                supplierResponse.ResponseMessage,
                supplierResponse.ResponseStatus,
                supplierResponse.CreatedAt
            });
        }

        // DELETE: api/SupplierResponses/5
        // Only the owning Supplier can delete pending quotations.
        [Authorize(Roles = "Supplier")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSupplierResponse(int id)
        {
            int? supplierId = GetCurrentUserId();

            if (supplierId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid response ID."
                });

            var supplierResponse = await _context.SupplierResponses
                .FirstOrDefaultAsync(r => r.ResponseId == id);

            if (supplierResponse == null)
            {
                return NotFound(new
                {
                    Message = "Supplier response not found."
                });
            }

            if (supplierResponse.SupplierId != supplierId.Value)
                return Forbid();

            if (!string.Equals(
                supplierResponse.ResponseStatus,
                "Pending",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    Message = "Only pending responses can be deleted."
                });
            }

            _context.SupplierResponses.Remove(supplierResponse);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                supplierId.Value,
                "Supplier",
                "Quotation Deletion",
                $"Supplier deleted quotation {supplierResponse.ResponseId}.");

            return Ok(new
            {
                Message = "Supplier response deleted successfully."
            });
        }

        // Farmer supply request information received from Farmer API.
        private class FarmerSupplyRequestData
        {
            public string? District { get; set; }
        }
    }
}
