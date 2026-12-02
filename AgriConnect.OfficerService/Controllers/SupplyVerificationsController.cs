
using AgriConnect.OfficerService.Data;
using AgriConnect.OfficerService.DTOs;
using AgriConnect.OfficerService.Models;
using AgriConnect.OfficerService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Net.Http.Headers;

namespace AgriConnect.OfficerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SupplyVerificationsController : ControllerBase
    {
        private readonly OfficerDbContext _context;
        private readonly HttpClient _supplierHttpClient;
        private readonly HttpClient _farmerHttpClient;
        private readonly ActivityLogger _activityLogger;
        private readonly JwtTokenService _jwtTokenService;

        public SupplyVerificationsController(
            OfficerDbContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ActivityLogger activityLogger, JwtTokenService jwtTokenService)
        {
            _context = context;
            _activityLogger = activityLogger;
            _jwtTokenService = jwtTokenService;

            string? supplierApi =
                configuration["ApiSettings:SupplierApi"];

            string? farmerApi =
                configuration["ApiSettings:FarmerApi"];

            if (!Uri.TryCreate(
                supplierApi, UriKind.Absolute, out Uri? supplierUri) ||
                (supplierUri.Scheme != Uri.UriSchemeHttp &&
                 supplierUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException(
                    "Supplier API address is missing or invalid.");
            }

            if (!Uri.TryCreate(
                farmerApi, UriKind.Absolute, out Uri? farmerUri) ||
                (farmerUri.Scheme != Uri.UriSchemeHttp &&
                 farmerUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException(
                    "Farmer API address is missing or invalid.");
            }

            _supplierHttpClient =
                httpClientFactory.CreateClient();

            _supplierHttpClient.BaseAddress = supplierUri;

            _farmerHttpClient =
                httpClientFactory.CreateClient();

            _farmerHttpClient.BaseAddress = farmerUri;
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

        // Create an authenticated request for another service.
        private HttpRequestMessage CreateAuthorizedRequest(
            HttpMethod method,
            string endpoint,
            object? body = null)
        {
            string authorization =
                Request.Headers.Authorization.ToString();

            if (string.IsNullOrWhiteSpace(authorization))
            {
                throw new UnauthorizedAccessException(
                    "Authentication token is missing.");
            }

            var message = new HttpRequestMessage(method, endpoint);

            message.Headers.TryAddWithoutValidation(
                "Authorization",
                authorization);

            if (body != null)
                message.Content = JsonContent.Create(body);

            return message;
        }

        // GET data from another authenticated API.
        private async Task<T?> GetApiDataAsync<T>(
            HttpClient client,
            string endpoint)
        {
            using var request = CreateAuthorizedRequest(
                HttpMethod.Get,
                endpoint);

            using var response =
                await client.SendAsync(request);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return default;

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    "Linked API request failed.",
                    null,
                    response.StatusCode);
            }

            return await response.Content.ReadFromJsonAsync<T>();
        }

        // PUT data to another authenticated API.
        private async Task UpdateApiDataAsync(
            HttpClient client,
            string endpoint,
            object data)
        {
            using var request = CreateAuthorizedRequest(
                HttpMethod.Put,
                endpoint,
                data);

            using var response =
                await client.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    "Unable to update linked API record.",
                    null,
                    response.StatusCode);
            }
        }

        // Convert linked API errors into appropriate responses.
        private IActionResult HandleApiError(HttpRequestException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
                return Unauthorized("Linked API authentication failed.");

            if (ex.StatusCode == HttpStatusCode.Forbidden)
                return Forbid();

            if (ex.StatusCode == HttpStatusCode.NotFound)
                return NotFound("Linked API record not found.");

            return StatusCode(
                503,
                "Unable to communicate with Farmer or Supplier API.");
        }

        // Validate verification status.
        private string? ValidateStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return null;

            string[] allowedStatuses =
            {
                "Verified",
                "Rejected"
            };

            return allowedStatuses.FirstOrDefault(s =>
                s.Equals(
                    status.Trim(),
                    StringComparison.OrdinalIgnoreCase));
        }

        // Get supplier quotation.
        private async Task<SupplierResponseData?> GetSupplierResponse(
            int responseId)
        {
            return await GetApiDataAsync<SupplierResponseData>(
                _supplierHttpClient,
                $"api/SupplierResponses/{responseId}");
        }

        // Update supplier quotation status.
        private async Task UpdateSupplierResponseStatus(
    SupplierResponseData quotation,
    string status)
        {
            // Generate an internal service token.
            string serviceToken = _jwtTokenService.GenerateToken(
                0,
                "OfficerService",
                "OfficerService");

            var update = new
            {
                ResponseStatus = status
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Put,
                $"api/SupplierResponses/{quotation.ResponseId}/status");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    serviceToken);

            request.Content = JsonContent.Create(update);

            using var response =
                await _supplierHttpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    "Unable to update Supplier quotation status.",
                    null,
                    response.StatusCode);
            }
        }
        // Get Farmer supply request.
        private async Task<FarmerSupplyRequestData?>
            GetFarmerSupplyRequest(int requestId)
        {
            return await GetApiDataAsync<FarmerSupplyRequestData>(
                _farmerHttpClient,
                $"api/SupplyRequests/{requestId}");
        }

        // Update Farmer supply request status.
        private async Task UpdateFarmerSupplyRequestStatus(
            int requestId,
            string status)
        {
            await UpdateApiDataAsync(
                _farmerHttpClient,
                $"api/SupplyRequests/{requestId}/status",
                new
                {
                    RequestStatus = status
                });
        }

        // Get Supplier information.
        private async Task<SupplierData?> GetSupplier(
            int supplierId)
        {
            return await GetApiDataAsync<SupplierData>(
                _supplierHttpClient,
                $"api/Suppliers/{supplierId}");
        }

        // Check Officer, Farmer and Supplier district matching.
        private async Task<bool> IsQuotationInOfficerDistrictAsync(
            int officerId,
            SupplierResponseData quotation)
        {
            var officer = await _context.AgricultureOfficers
                .FirstOrDefaultAsync(o =>
                    o.OfficerId == officerId &&
                    o.IsActive == true);

            if (officer == null ||
                string.IsNullOrWhiteSpace(officer.District))
            {
                return false;
            }

            var farmerRequest = await GetFarmerSupplyRequest(
                quotation.RequestId);

            var supplier = await GetSupplier(
                quotation.SupplierId);

            if (farmerRequest == null ||
                supplier == null ||
                string.IsNullOrWhiteSpace(farmerRequest.District) ||
                string.IsNullOrWhiteSpace(supplier.District))
            {
                return false;
            }

            string officerDistrict = officer.District.Trim();

            return string.Equals(
                       officerDistrict,
                       farmerRequest.District.Trim(),
                       StringComparison.OrdinalIgnoreCase)
                   &&
                   string.Equals(
                       officerDistrict,
                       supplier.District.Trim(),
                       StringComparison.OrdinalIgnoreCase);
        }

        // Check whether Officer can access a verification.
        private bool CanAccessVerification(int officerId)
        {
            if (User.IsInRole("Admin"))
                return true;

            return GetCurrentOfficerId() == officerId;
        }

        // GET: api/SupplyVerifications
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllVerifications()
        {
            var verifications = await _context.SupplyVerifications
                .AsNoTracking()
                .OrderByDescending(v => v.VerifiedAt)
                .ToListAsync();

            if (User.IsInRole("Officer"))
            {
                int? officerId = GetCurrentOfficerId();

                if (officerId == null)
                    return Forbid();

                verifications = verifications
                    .Where(v => v.OfficerId == officerId.Value)
                    .ToList();
            }

            return Ok(verifications);
        }

        // GET: api/SupplyVerifications/5
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetVerificationById(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid verification ID.");

            var verification = await _context.SupplyVerifications
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.VerificationId == id);

            if (verification == null)
                return NotFound("Verification not found.");

            if (!CanAccessVerification(verification.OfficerId))
                return Forbid();

            return Ok(verification);
        }

        // GET: api/SupplyVerifications/officer/5
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet("officer/{officerId}")]
        public async Task<IActionResult> GetVerificationsByOfficer(
            int officerId)
        {
            if (officerId <= 0)
                return BadRequest("Invalid officer ID.");

            if (!CanAccessVerification(officerId))
                return Forbid();

            var verifications = await _context.SupplyVerifications
                .AsNoTracking()
                .Where(v => v.OfficerId == officerId)
                .OrderByDescending(v => v.VerifiedAt)
                .ToListAsync();

            return Ok(verifications);
        }

        // GET: api/SupplyVerifications/request/5
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet("request/{requestId}")]
        public async Task<IActionResult> GetVerificationsByRequest(
            int requestId)
        {
            if (requestId <= 0)
                return BadRequest("Invalid request ID.");

            var query = _context.SupplyVerifications
                .AsNoTracking()
                .Where(v => v.RequestId == requestId);

            if (User.IsInRole("Officer"))
            {
                int? officerId = GetCurrentOfficerId();

                if (officerId == null)
                    return Forbid();

                query = query.Where(v =>
                    v.OfficerId == officerId.Value);
            }

            var verifications = await query
                .OrderByDescending(v => v.VerifiedAt)
                .ToListAsync();

            return Ok(verifications);
        }

        // GET: api/SupplyVerifications/response/5
        [Authorize(Roles = "Officer,Admin")]
        [HttpGet("response/{responseId}")]
        public async Task<IActionResult> GetVerificationByResponse(
            int responseId)
        {
            if (responseId <= 0)
                return BadRequest("Invalid response ID.");

            var verification = await _context.SupplyVerifications
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.ResponseId == responseId);

            if (verification == null)
                return NotFound("Verification not found.");

            if (!CanAccessVerification(verification.OfficerId))
                return Forbid();

            return Ok(verification);
        }

        // POST: api/SupplyVerifications
        // Only authenticated Officers can create verifications.
        [Authorize(Roles = "Officer")]
        [HttpPost]
        public async Task<IActionResult> CreateVerification(
            [FromBody] CreateSupplyVerificationRequest request)
        {
            if (request == null)
                return BadRequest("Verification details are required.");

            int? officerId = GetCurrentOfficerId();

            if (officerId == null ||
                request.OfficerId != officerId.Value)
            {
                return Forbid();
            }

            if (request.ResponseId <= 0)
                return BadRequest(
                    "A valid supplier quotation ID is required.");

            if (request.RequestId <= 0)
                return BadRequest(
                    "A valid supply request ID is required.");

            string? status = ValidateStatus(
                request.VerificationStatus);

            if (status == null)
            {
                return BadRequest(
                    "Invalid status. Use Verified or Rejected.");
            }

            var officer = await _context.AgricultureOfficers
                .FirstOrDefaultAsync(o =>
                    o.OfficerId == officerId.Value &&
                    o.IsActive == true);

            if (officer == null)
                return Forbid();

            SupplierResponseData? quotation;

            try
            {
                quotation = await GetSupplierResponse(
                    request.ResponseId);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized();
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "Supplier API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Supplier API request timed out.");
            }

            if (quotation == null)
                return NotFound("Supplier quotation not found.");

            if (quotation.RequestId != request.RequestId)
            {
                return BadRequest(
                    "The quotation does not belong to this supply request.");
            }

            // Only pending quotations can receive their first decision.
            if (!string.Equals(
                quotation.ResponseStatus,
                "Pending",
                StringComparison.OrdinalIgnoreCase))
            {
                return Conflict(
                    "This quotation has already received a decision.");
            }

            bool districtMatches;

            try
            {
                districtMatches =
                    await IsQuotationInOfficerDistrictAsync(
                        officerId.Value,
                        quotation);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized();
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "A linked API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "A linked API request timed out.");
            }

            if (!districtMatches)
            {
                return BadRequest(
                    "You can only verify quotations from your assigned district.");
            }

            bool alreadyVerified =
                await _context.SupplyVerifications
                    .AnyAsync(v => v.ResponseId == request.ResponseId);

            if (alreadyVerified)
            {
                return Conflict(
                    "This supplier quotation has already been verified.");
            }

            FarmerSupplyRequestData? farmerRequest;

            try
            {
                farmerRequest = await GetFarmerSupplyRequest(
                    request.RequestId);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized();
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "Farmer API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Farmer API request timed out.");
            }

            if (farmerRequest == null)
                return NotFound("Farmer supply request not found.");

            string oldSupplierStatus = quotation.ResponseStatus;
            string oldFarmerStatus = farmerRequest.RequestStatus;

            bool farmerUpdated = false;

            try
            {
                await UpdateSupplierResponseStatus(
                    quotation,
                    status);

                if (status == "Verified")
                {
                    await UpdateFarmerSupplyRequestStatus(
                        request.RequestId,
                        "Verified");

                    farmerUpdated = true;
                }

                var verification = new SupplyVerification
                {
                    RequestId = request.RequestId,
                    ResponseId = request.ResponseId,
                    OfficerId = officerId.Value,
                    VerificationStatus = status,
                    VerificationRemarks =
                        request.VerificationRemarks?.Trim(),
                    VerifiedAt = DateTime.UtcNow
                };

                _context.SupplyVerifications.Add(verification);

                await _context.SaveChangesAsync();

                await _activityLogger.LogActivityAsync(
                    officerId.Value,
                    "Officer",
                    "Quotation Verification",
                    $"Officer {officerId.Value} set quotation {verification.ResponseId} to {verification.VerificationStatus}.");

                return CreatedAtAction(
                    nameof(GetVerificationById),
                    new { id = verification.VerificationId },
                    verification);
            }
            catch (HttpRequestException ex)
            {
                // Best-effort restoration if another service fails.
                try
                {
                    await UpdateSupplierResponseStatus(
                        quotation,
                        oldSupplierStatus);

                    if (farmerUpdated)
                    {
                        await UpdateFarmerSupplyRequestStatus(
                            request.RequestId,
                            oldFarmerStatus);
                    }
                }
                catch (Exception rollbackError)
                {
                    Console.WriteLine(
                        "Verification rollback failed: " +
                        rollbackError.Message);
                }

                return HandleApiError(ex);
            }
            catch (DbUpdateException)
            {
                try
                {
                    await UpdateSupplierResponseStatus(
                        quotation,
                        oldSupplierStatus);

                    if (farmerUpdated)
                    {
                        await UpdateFarmerSupplyRequestStatus(
                            request.RequestId,
                            oldFarmerStatus);
                    }
                }
                catch (Exception rollbackError)
                {
                    Console.WriteLine(
                        "Verification rollback failed: " +
                        rollbackError.Message);
                }

                return StatusCode(
                    500,
                    "Verification could not be saved.");
            }
        }

        // PUT: api/SupplyVerifications/5
        // Officers can update their own verifications.
        // Admins can update any verification.
        [Authorize(Roles = "Officer,Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVerification(
            int id,
            [FromBody] UpdateSupplyVerificationRequest request)
        {
            if (id <= 0)
                return BadRequest("Invalid verification ID.");

            if (request == null)
                return BadRequest("Verification details are required.");

            string? status = ValidateStatus(
                request.VerificationStatus);

            if (status == null)
            {
                return BadRequest(
                    "Invalid status. Use Verified or Rejected.");
            }

            var verification = await _context.SupplyVerifications
                .FirstOrDefaultAsync(v => v.VerificationId == id);

            if (verification == null)
                return NotFound("Verification not found.");

            if (!CanAccessVerification(verification.OfficerId))
                return Forbid();

            if (verification.ResponseId == null)
            {
                return BadRequest(
                    "This verification has no linked supplier quotation.");
            }

            SupplierResponseData? quotation;

            try
            {
                quotation = await GetSupplierResponse(
                    verification.ResponseId.Value);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "Supplier API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Supplier API request timed out.");
            }

            if (quotation == null)
                return NotFound("Supplier quotation not found.");

            bool districtMatches;

            try
            {
                districtMatches =
                    await IsQuotationInOfficerDistrictAsync(
                        verification.OfficerId,
                        quotation);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "A linked API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "A linked API request timed out.");
            }

            if (!districtMatches)
            {
                return BadRequest(
                    "This quotation is outside the Officer's assigned district.");
            }

            FarmerSupplyRequestData? farmerRequest;

            try
            {
                farmerRequest = await GetFarmerSupplyRequest(
                    verification.RequestId);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "Farmer API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Farmer API request timed out.");
            }

            if (farmerRequest == null)
                return NotFound("Farmer supply request not found.");

            string oldSupplierStatus = quotation.ResponseStatus;
            string oldFarmerStatus = farmerRequest.RequestStatus;

            string oldVerificationStatus =
                verification.VerificationStatus;

            string? oldRemarks =
                verification.VerificationRemarks;

            DateTime? oldVerifiedAt =
                verification.VerifiedAt;

            bool farmerUpdated = false;

            try
            {
                await UpdateSupplierResponseStatus(
                    quotation,
                    status);

                string newFarmerStatus =
                    status == "Verified" ? "Verified" : "Pending";

                await UpdateFarmerSupplyRequestStatus(
                    verification.RequestId,
                    newFarmerStatus);

                farmerUpdated = true;

                verification.VerificationStatus = status;
                verification.VerificationRemarks =
                    request.VerificationRemarks?.Trim();

                verification.VerifiedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                await _activityLogger.LogActivityAsync(
                    GetCurrentOfficerId(),
                    User.IsInRole("Admin") ? "Admin" : "Officer",
                    "Verification Update",
                    $"Verification {verification.VerificationId} updated to {status}.");

                return Ok(new
                {
                    Message =
                        "Supplier quotation verification updated successfully.",
                    Verification = verification
                });
            }
            catch (HttpRequestException ex)
            {
                try
                {
                    await UpdateSupplierResponseStatus(
                        quotation,
                        oldSupplierStatus);

                    if (farmerUpdated)
                    {
                        await UpdateFarmerSupplyRequestStatus(
                            verification.RequestId,
                            oldFarmerStatus);
                    }
                }
                catch (Exception rollbackError)
                {
                    Console.WriteLine(
                        "Verification rollback failed: " +
                        rollbackError.Message);
                }

                return HandleApiError(ex);
            }
            catch (DbUpdateException)
            {
                verification.VerificationStatus =
                    oldVerificationStatus;

                verification.VerificationRemarks = oldRemarks;
                verification.VerifiedAt = oldVerifiedAt;

                try
                {
                    await UpdateSupplierResponseStatus(
                        quotation,
                        oldSupplierStatus);

                    if (farmerUpdated)
                    {
                        await UpdateFarmerSupplyRequestStatus(
                            verification.RequestId,
                            oldFarmerStatus);
                    }
                }
                catch (Exception rollbackError)
                {
                    Console.WriteLine(
                        "Verification rollback failed: " +
                        rollbackError.Message);
                }

                return StatusCode(
                    500,
                    "Verification update could not be saved.");
            }
        }

        // DELETE: api/SupplyVerifications/5
        // Officers can delete their own records.
        // Admins can delete any verification.
        [Authorize(Roles = "Officer,Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVerification(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid verification ID.");

            var verification = await _context.SupplyVerifications
                .FirstOrDefaultAsync(v => v.VerificationId == id);

            if (verification == null)
                return NotFound("Verification not found.");

            if (!CanAccessVerification(verification.OfficerId))
                return Forbid();

            // Old test records without quotation references.
            if (verification.ResponseId == null)
            {
                _context.SupplyVerifications.Remove(verification);

                await _context.SaveChangesAsync();

                return Ok(
                    "Old verification deleted successfully.");
            }

            SupplierResponseData? quotation;

            try
            {
                quotation = await GetSupplierResponse(
                    verification.ResponseId.Value);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "Supplier API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Supplier API request timed out.");
            }

            if (quotation == null)
                return NotFound("Supplier quotation not found.");

            bool districtMatches;

            try
            {
                districtMatches =
                    await IsQuotationInOfficerDistrictAsync(
                        verification.OfficerId,
                        quotation);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "A linked API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "A linked API request timed out.");
            }

            if (!districtMatches)
            {
                return BadRequest(
                    "This quotation is outside the Officer's assigned district.");
            }

            FarmerSupplyRequestData? farmerRequest;

            try
            {
                farmerRequest = await GetFarmerSupplyRequest(
                    verification.RequestId);
            }
            catch (HttpRequestException ex)
            {
                return HandleApiError(ex);
            }
            catch (JsonException)
            {
                return StatusCode(
                    502,
                    "Farmer API returned invalid data.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Farmer API request timed out.");
            }

            if (farmerRequest == null)
                return NotFound("Farmer supply request not found.");

            string oldSupplierStatus = quotation.ResponseStatus;
            string oldFarmerStatus = farmerRequest.RequestStatus;

            try
            {
                // Reset quotation and request to Pending.
                await UpdateSupplierResponseStatus(
                    quotation,
                    "Pending");

                await UpdateFarmerSupplyRequestStatus(
                    verification.RequestId,
                    "Pending");

                _context.SupplyVerifications.Remove(verification);

                await _context.SaveChangesAsync();

                await _activityLogger.LogActivityAsync(
                    GetCurrentOfficerId(),
                    User.IsInRole("Admin") ? "Admin" : "Officer",
                    "Verification Deletion",
                    $"Verification {id} was deleted.");

                return Ok(
                    "Verification deleted successfully.");
            }
            catch (HttpRequestException ex)
            {
                try
                {
                    await UpdateSupplierResponseStatus(
                        quotation,
                        oldSupplierStatus);

                    await UpdateFarmerSupplyRequestStatus(
                        verification.RequestId,
                        oldFarmerStatus);
                }
                catch (Exception rollbackError)
                {
                    Console.WriteLine(
                        "Verification rollback failed: " +
                        rollbackError.Message);
                }

                return HandleApiError(ex);
            }
            catch (DbUpdateException)
            {
                try
                {
                    await UpdateSupplierResponseStatus(
                        quotation,
                        oldSupplierStatus);

                    await UpdateFarmerSupplyRequestStatus(
                        verification.RequestId,
                        oldFarmerStatus);
                }
                catch (Exception rollbackError)
                {
                    Console.WriteLine(
                        "Verification rollback failed: " +
                        rollbackError.Message);
                }

                return StatusCode(
                    500,
                    "Verification deletion could not be saved.");
            }
        }

        // Data received from Supplier API.
        private class SupplierResponseData
        {
            public int ResponseId { get; set; }

            public int SupplierId { get; set; }

            public int RequestId { get; set; }

            public decimal OfferedPrice { get; set; }

            public decimal AvailableQuantity { get; set; }

            public int EstimatedDeliveryDays { get; set; }

            public decimal DeliveryCharge { get; set; }

            public string? ResponseMessage { get; set; }

            public string ResponseStatus { get; set; } = "Pending";
        }

        // Data received from Farmer API.
        private class FarmerSupplyRequestData
        {
            public int RequestId { get; set; }

            public string? District { get; set; }

            public string RequestStatus { get; set; } = "Pending";
        }

        // Data received from Supplier API.
        private class SupplierData
        {
            public int SupplierId { get; set; }

            public string? District { get; set; }
        }
    }
}
