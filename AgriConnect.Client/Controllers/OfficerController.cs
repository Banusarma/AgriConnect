
using AgriConnect.Client.Models;
using AgriConnect.Client.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AgriConnect.Client.Controllers
{
    public class OfficerController : Controller
    {
        private readonly ApiService _api;
        private readonly ILogger<OfficerController> _logger;

        public OfficerController(
            ApiService api,
            ILogger<OfficerController> logger)
        {
            _api = api;
            _logger = logger;
        }

        private int? GetOfficerId()
        {
            if (HttpContext.Session.GetString("UserRole") != "Officer")
                return null;

            return HttpContext.Session.GetInt32("UserId");
        }

        public IActionResult Dashboard()
        {
            if (GetOfficerId() == null)
                return RedirectToAction("Login", "Account");

            ViewBag.Name = HttpContext.Session.GetString("UserName");

            return View();
        }

        public async Task<IActionResult> Verifications()
        {
            int? officerId = GetOfficerId();

            if (officerId == null)
                return RedirectToAction("Login", "Account");

            ViewBag.Verifications = "[]";
            ViewBag.Requests = "[]";
            ViewBag.Quotations = "[]";

            try
            {
                // Get officer details and assigned district.
                string officerJson = await _api.GetAsync(
                    "Officer",
                    $"api/AgricultureOfficers/{officerId}");

                using JsonDocument officerDocument =
                    JsonDocument.Parse(officerJson);

                if (!officerDocument.RootElement.TryGetProperty(
                    "district", out JsonElement districtElement))
                {
                    throw new InvalidOperationException(
                        "Officer district information is missing.");
                }

                string officerDistrict =
                    districtElement.GetString() ?? "";

                if (string.IsNullOrWhiteSpace(officerDistrict))
                {
                    ViewBag.ApiError =
                        "Your district has not been assigned. Please contact the administrator.";

                    return View();
                }

                // Get verification history.
                ViewBag.Verifications = await _api.GetAsync(
                    "Officer",
                    $"api/SupplyVerifications/officer/{officerId}");

                // Get farmer supply requests.
                string requestsJson = await _api.GetAsync(
                    "Farmer",
                    "api/SupplyRequests");

                using JsonDocument requestsDocument =
                    JsonDocument.Parse(requestsJson);

                if (requestsDocument.RootElement.ValueKind !=
                    JsonValueKind.Array)
                {
                    throw new InvalidOperationException(
                        "Invalid supply requests response.");
                }

                var districtRequests = new List<JsonElement>();
                var districtQuotations = new List<JsonElement>();

                // Filter requests by officer district.
                foreach (var request in
                    requestsDocument.RootElement.EnumerateArray())
                {
                    if (!request.TryGetProperty(
                        "district", out JsonElement district))
                    {
                        continue;
                    }

                    string requestDistrict =
                        district.GetString() ?? "";

                    if (!string.Equals(
                        officerDistrict.Trim(),
                        requestDistrict.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    districtRequests.Add(request.Clone());

                    if (!request.TryGetProperty(
                        "requestId", out JsonElement requestIdElement))
                    {
                        continue;
                    }

                    int requestId = requestIdElement.GetInt32();

                    // Get supplier quotations for this request.
                    string quotationsJson = await _api.GetAsync(
                        "Supplier",
                        $"api/SupplierResponses/request/{requestId}");

                    using JsonDocument quotationsDocument =
                        JsonDocument.Parse(quotationsJson);

                    if (quotationsDocument.RootElement.ValueKind !=
                        JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (var quotation in
                        quotationsDocument.RootElement.EnumerateArray())
                    {
                        districtQuotations.Add(quotation.Clone());
                    }
                }

                ViewBag.Requests =
                    JsonSerializer.Serialize(districtRequests);

                ViewBag.Quotations =
                    JsonSerializer.Serialize(districtQuotations);

                ViewBag.OfficerDistrict = officerDistrict;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading officer verification information.");

                ViewBag.ApiError =
                    "Unable to load verification information. Please try again later.";
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVerification(
            SupplyVerificationViewModel model)
        {
            int? officerId = GetOfficerId();

            if (officerId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Please enter valid verification details.";

                return RedirectToAction("Verifications");
            }

            var verification = new
            {
                RequestId = model.RequestId,
                ResponseId = model.ResponseId,
                OfficerId = officerId.Value,
                model.VerificationStatus,
                model.VerificationRemarks
            };

            try
            {
                await _api.PostAsync(
                    "Officer",
                    "api/SupplyVerifications",
                    verification);

                TempData["Message"] =
                    "Verification submitted successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error creating supply verification.");

                TempData["Error"] =
                    "Unable to submit verification. Please try again.";
            }

            return RedirectToAction("Verifications");
        }
    }
}
