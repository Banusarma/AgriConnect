using AgriConnect.Client.Models;
using AgriConnect.Client.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.Client.Controllers
{
    public class FarmerController : Controller
    {
        private readonly ApiService _api;

        public FarmerController(ApiService api)
        {
            _api = api;
        }

        private int? GetFarmerId()
        {
            if (HttpContext.Session.GetString("UserRole") != "Farmer")
                return null;

            return HttpContext.Session.GetInt32("UserId");
        }

        public async Task<IActionResult> Dashboard()
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            ViewBag.Name = HttpContext.Session.GetString("UserName");

            try
            {
                ViewBag.Requests = await _api.GetAsync(
     "Farmer", $"api/SupplyRequests/farmer/{farmerId}");

                ViewBag.Crops = await _api.GetAsync(
     "Farmer", $"api/CropListings/farmer/{farmerId}");
            }
            catch
            {
                ViewBag.Requests = "[]";
                ViewBag.Crops = "[]";

                ViewBag.ApiError =
                    "Unable to load dashboard information. Please try again.";
            }

            return View();
        }


        public async Task<IActionResult> SupplyRequests()
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            ViewBag.FarmerId = farmerId;

            try
            {
                ViewBag.Requests = await _api.GetAsync(
                    "Farmer",
                    $"api/SupplyRequests/farmer/{farmerId}");
            }
            catch (Exception ex)
            {
                ViewBag.Requests = "[]";
                ViewBag.ApiError = ex.Message;
            }

            return View();
        }


        [HttpPost]
        public async Task<IActionResult> CreateSupplyRequest(
    SupplyRequestViewModel model)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid supply request details.";
                return RedirectToAction("SupplyRequests");
            }

            var request = new
            {
                FarmerId = farmerId.Value,
                model.ProductName,
                model.Quantity,
                model.Unit,
                model.DeliveryLocation,
                model.District,
                model.PreferredDate,
                model.Description
            };

            try
            {
                await _api.PostAsync(
                    "Farmer", "api/SupplyRequests", request);

                TempData["Message"] = "Supply request submitted.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to submit the supply request. Please try again.";
            }

            return RedirectToAction("SupplyRequests");
        }

        public async Task<IActionResult> CropListings()
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            ViewBag.FarmerId = farmerId;

            try
            {
                ViewBag.Crops = await _api.GetAsync("Farmer", $"api/CropListings/farmer/{farmerId}");
            }
            catch (Exception ex)
            {
                ViewBag.Crops = "[]";
                ViewBag.ApiError = ex.Message;
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateCropListing(
    CropListingViewModel model)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid crop listing details.";
                return RedirectToAction("CropListings");
            }

            var crop = new
            {
                FarmerId = farmerId.Value,
                model.CropName,
                model.QuantityAvailable,
                model.Unit,
                model.PricePerUnit,
                model.Location,
                model.HarvestDate
            };

            try
            {
                await _api.PostAsync(
                    "Farmer", "api/CropListings", crop);

                TempData["Message"] = "Crop listing created.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to create the crop listing. Please try again.";
            }

            return RedirectToAction("CropListings");
        }
        // Check whether a request belongs to the logged-in farmer
        private async Task<bool> IsMyRequest(int farmerId, int requestId)
        {
            try
            {
                var response = await _api.GetAsync(
                    "Farmer",
                    $"api/SupplyRequests/farmer/{farmerId}");

                using var document = System.Text.Json.JsonDocument.Parse(response);

                return document.RootElement.EnumerateArray()
                    .Any(r =>
                        r.GetProperty("requestId").GetInt32() == requestId);
            }
            catch
            {
                return false;
            }
        }

        // GET: Edit Supply Request
        [HttpGet]
        public async Task<IActionResult> EditSupplyRequest(int id)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!await IsMyRequest(farmerId.Value, id))
            {
                TempData["Error"] = "Request not found.";
                return RedirectToAction("SupplyRequests");
            }

            try
            {
                var response = await _api.GetAsync(
                    "Farmer",
                    $"api/SupplyRequests/{id}");

                var request = System.Text.Json.JsonSerializer
                    .Deserialize<SupplyRequestViewModel>(
                        response,
                        new System.Text.Json.JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (request == null)
                {
                    TempData["Error"] = "Request not found.";
                    return RedirectToAction("SupplyRequests");
                }

                ViewBag.RequestId = id;

                return View(request);
            }
            catch
            {
                TempData["Error"] = "Unable to load the request.";
                return RedirectToAction("SupplyRequests");
            }
        }
        // POST: Edit Supply Request
        [HttpPost]
        public async Task<IActionResult> EditSupplyRequest(
            int id, SupplyRequestViewModel model)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!await IsMyRequest(farmerId.Value, id))
            {
                TempData["Error"] = "Request not found.";
                return RedirectToAction("SupplyRequests");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.RequestId = id;
                return View(model);
            }
            try
            {
                var request = new
                {
                    FarmerId = farmerId.Value,
                    model.ProductName,
                    model.Quantity,
                    model.Unit,
                    model.DeliveryLocation,
                    model.District,
                    model.PreferredDate,
                    model.Description
                };

                await _api.PutAsync(
                    "Farmer",
                    $"api/SupplyRequests/{id}",
                    request);

                TempData["Message"] = "Supply request updated successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to update supply request.";
            }

            return RedirectToAction("SupplyRequests");
        }

        // POST: Delete Supply Request
        [HttpPost]
        public async Task<IActionResult> DeleteSupplyRequest(int id)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!await IsMyRequest(farmerId.Value, id))
            {
                TempData["Error"] = "Request not found.";
                return RedirectToAction("SupplyRequests");
            }

            try
            {
                await _api.DeleteAsync(
                    "Farmer",
                    $"api/SupplyRequests/{id}");

                TempData["Message"] = "Supply request deleted successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to delete supply request.";
            }

            return RedirectToAction("SupplyRequests");
        }

        // Check whether a crop listing belongs to the logged-in farmer
        private async Task<bool> IsMyCrop(int farmerId, int cropListingId)
        {
            try
            {
                var response = await _api.GetAsync(
                    "Farmer",
                    $"api/CropListings/farmer/{farmerId}");

                using var document =
                    System.Text.Json.JsonDocument.Parse(response);

                return document.RootElement.EnumerateArray()
                    .Any(c =>
                        c.GetProperty("cropListingId").GetInt32()
                        == cropListingId);
            }
            catch
            {
                return false;
            }
        }




        [HttpGet]
        public async Task<IActionResult> ViewQuotations(int requestId)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            bool isMyRequest = await IsMyRequest(farmerId.Value, requestId);

            if (!isMyRequest)
                return NotFound("Supply request not found.");

            try
            {
                // Get the farmer's original supply request
                var requestJson = await _api.GetAsync(
                    "Farmer",
                    $"api/SupplyRequests/{requestId}");

                using var requestDoc =
                    System.Text.Json.JsonDocument.Parse(requestJson);

                decimal requestedQuantity =
                    requestDoc.RootElement
                        .GetProperty("quantity")
                        .GetDecimal();

                // Get supplier quotations
                ViewBag.Quotations = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierResponses/request/{requestId}");

                ViewBag.RequestId = requestId;
                ViewBag.RequestedQuantity = requestedQuantity;
            }
            catch
            {
                ViewBag.Quotations = "[]";
                ViewBag.RequestedQuantity = 0;

                ViewBag.ApiError =
                    "Unable to load quotation details. Please try again.";
            }

            return View();
        }

        // GET: Edit Crop Listing
        [HttpGet]
        public async Task<IActionResult> EditCropListing(int id)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!await IsMyCrop(farmerId.Value, id))
            {
                TempData["Error"] = "Crop listing not found.";
                return RedirectToAction("CropListings");
            }

            try
            {
                var response = await _api.GetAsync(
                    "Farmer",
                    $"api/CropListings/{id}");

                var crop = System.Text.Json.JsonSerializer
                    .Deserialize<CropListingViewModel>(
                        response,
                        new System.Text.Json.JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (crop == null)
                {
                    TempData["Error"] = "Crop listing not found.";
                    return RedirectToAction("CropListings");
                }

                ViewBag.CropListingId = id;

                return View(crop);
            }
            catch
            {
                TempData["Error"] = "Unable to load crop listing.";
                return RedirectToAction("CropListings");
            }
        }

        // POST: Edit Crop Listing
        [HttpPost]
        public async Task<IActionResult> EditCropListing(
            int id, CropListingViewModel model)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!await IsMyCrop(farmerId.Value, id))
            {
                TempData["Error"] = "Crop listing not found.";
                return RedirectToAction("CropListings");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CropListingId = id;
                return View(model);
            }

            var crop = new
            {
                FarmerId = farmerId.Value,
                model.CropName,
                model.QuantityAvailable,
                model.Unit,
                model.PricePerUnit,
                model.Location,
                model.HarvestDate
            };

            try
            {
                await _api.PutAsync(
                    "Farmer",
                    $"api/CropListings/{id}",
                    crop);

                TempData["Message"] =
                    "Crop listing updated successfully.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to update crop listing.";
            }

            return RedirectToAction("CropListings");
        }

        // POST: Delete Crop Listing
        [HttpPost]
        public async Task<IActionResult> DeleteCropListing(int id)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!await IsMyCrop(farmerId.Value, id))
            {
                TempData["Error"] = "Crop listing not found.";
                return RedirectToAction("CropListings");
            }

            try
            {
                await _api.DeleteAsync(
                    "Farmer",
                    $"api/CropListings/{id}");

                TempData["Message"] =
                    "Crop listing deleted successfully.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to delete crop listing.";
            }

            return RedirectToAction("CropListings");
        }
        // GET: Confirm Order
        [HttpGet]
        public async Task<IActionResult> ConfirmOrder(int requestId, int responseId)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!await IsMyRequest(farmerId.Value, requestId))
            {
                TempData["Error"] = "Supply request not found.";
                return RedirectToAction("SupplyRequests");
            }

            try
            {
                // Get selected supplier quotation
                var quotationJson = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierResponses/{responseId}");

                using var quotationDoc =
                    System.Text.Json.JsonDocument.Parse(quotationJson);

                var quotation = quotationDoc.RootElement;

                int quotationRequestId =
                    quotation.GetProperty("requestId").GetInt32();

                string status =
                    quotation.GetProperty("responseStatus").GetString() ?? "";

                if (quotationRequestId != requestId || status != "Verified")
                {
                    TempData["Error"] =
                        "This quotation is not available for ordering.";

                    return RedirectToAction("ViewQuotations",
                        new { requestId });
                }

                // Get the farmer's original supply request
                var requestJson = await _api.GetAsync(
                    "Farmer",
                    $"api/SupplyRequests/{requestId}");

                using var requestDoc =
                    System.Text.Json.JsonDocument.Parse(requestJson);

                var request = requestDoc.RootElement;

                decimal requestedQuantity =
                    request.GetProperty("quantity").GetDecimal();

                decimal availableQuantity =
                    quotation.GetProperty("availableQuantity").GetDecimal();

                if (availableQuantity < requestedQuantity)
                {
                    TempData["Error"] =
                        "The supplier does not have enough quantity available.";

                    return RedirectToAction("ViewQuotations",
                        new { requestId });
                }

                decimal pricePerUnit =
                    quotation.GetProperty("offeredPrice").GetDecimal();

                decimal deliveryCharge =
                    quotation.GetProperty("deliveryCharge").GetDecimal();

                decimal totalAmount =
                    (requestedQuantity * pricePerUnit) + deliveryCharge;

                // Send details to the confirmation view
                ViewBag.RequestId = requestId;
                ViewBag.ResponseId = responseId;
                ViewBag.ProductName =
                    request.GetProperty("productName").GetString();

                ViewBag.Quantity = requestedQuantity;
                ViewBag.Unit = request.GetProperty("unit").GetString();

                ViewBag.SupplierId =
                    quotation.GetProperty("supplierId").GetInt32();

                ViewBag.PricePerUnit = pricePerUnit;
                ViewBag.DeliveryCharge = deliveryCharge;
                ViewBag.TotalAmount = totalAmount;

                ViewBag.DeliveryLocation =
                    request.GetProperty("deliveryLocation").GetString();

                ViewBag.PreferredDate =
                    request.GetProperty("preferredDate").GetDateTime();

                return View();
            }
            catch
            {
                TempData["Error"] =
                    "Unable to load order confirmation details.";

                return RedirectToAction("ViewQuotations",
                    new { requestId });
            }
        }
        

        // POST: Confirm Order
        [HttpPost]
        [ActionName("ConfirmOrder")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmOrderSubmit(
            int requestId, int responseId)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            if (!await IsMyRequest(farmerId.Value, requestId))
            {
                TempData["Error"] = "Supply request not found.";
                return RedirectToAction("SupplyRequests");
            }

            try
            {
                var order = new
                {
                    RequestId = requestId,
                    ResponseId = responseId,
                    FarmerId = farmerId.Value
                };

                await _api.PostAsync(
                    "Farmer",
                    "api/Orders",
                    order);

                TempData["Message"] =
                    "Order confirmed successfully!";

                return RedirectToAction("MyOrders");
            }
            catch
            {
                TempData["Error"] =
                    "Unable to confirm your order. Please try again.";

                return RedirectToAction("ViewQuotations",
                    new { requestId });
            }
        }


        // GET: Farmer's Orders
        [HttpGet]
        public async Task<IActionResult> MyOrders()
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Orders = await _api.GetAsync(
                    "Farmer",
                    $"api/Orders/farmer/{farmerId}");
            }
            catch
            {
                ViewBag.Orders = "[]";

                ViewBag.ApiError =
                    "Unable to load your orders. Please try again.";
            }

            return View();
        }

        // GET: Farmer/Notifications
        [HttpGet]
        public async Task<IActionResult> Notifications()
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Notifications = await _api.GetAsync(
                    "Farmer",
                    $"api/Notifications/farmer/{farmerId}");
            }
            catch
            {
                ViewBag.Notifications = "[]";
                ViewBag.ApiError =
                    "Unable to load notifications. Please try again.";
            }

            return View();
        }


        // POST: Farmer/MarkNotificationAsRead
        [HttpPost]
        public async Task<IActionResult> MarkNotificationAsRead(int id)
        {
            int? farmerId = GetFarmerId();

            if (farmerId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                // Get notifications belonging to this farmer
                var notificationsJson = await _api.GetAsync(
                    "Farmer",
                    $"api/Notifications/farmer/{farmerId}");

                using var document =
                    System.Text.Json.JsonDocument.Parse(notificationsJson);

                bool ownsNotification = document.RootElement
                    .EnumerateArray()
                    .Any(n =>
                        n.GetProperty("notificationId").GetInt32() == id);

                if (!ownsNotification)
                {
                    TempData["Error"] = "Notification not found.";
                    return RedirectToAction("Notifications");
                }

                await _api.PutAsync(
                    "Farmer",
                    $"api/Notifications/{id}/read",
                    new { });

                TempData["Message"] = "Notification marked as read.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to update notification. Please try again.";
            }

            return RedirectToAction("Notifications");
        }


    }
}
