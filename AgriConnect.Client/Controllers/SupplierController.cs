
using AgriConnect.Client.Models;
using AgriConnect.Client.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AgriConnect.Client.Controllers
{
    public class SupplierController : Controller
    {
        private readonly ApiService _api;

        public SupplierController(ApiService api)
        {
            _api = api;
        }

        private int? GetSupplierId()
        {
            if (HttpContext.Session.GetString("UserRole") != "Supplier")
                return null;

            return HttpContext.Session.GetInt32("UserId");
        }

        public IActionResult Dashboard()
        {
            if (GetSupplierId() == null)
                return RedirectToAction("Login", "Account");

            ViewBag.Name = HttpContext.Session.GetString("UserName");

            return View();
        }

        public async Task<IActionResult> Products()
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Products = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierProducts/supplier/{supplierId}");
            }
            catch (Exception ex)
            {
                ViewBag.Products = "[]";
                ViewBag.ApiError = ex.Message;
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct(
            SupplierProductViewModel model)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid product details.";
                return RedirectToAction("Products");
            }

            try
            {
                var product = new
                {
                    SupplierId = supplierId.Value,
                    model.ProductName,
                    model.Category,
                    model.Description,
                    model.Unit,
                    model.UnitPrice,
                    model.AvailableStock
                };

                await _api.PostAsync(
                    "Supplier",
                    "api/SupplierProducts",
                    product);

                TempData["Message"] = "Product added successfully.";
            }
            catch (Exception)
            {
                TempData["Error"] = "Unable to add the product. Please try again.";
            }

            return RedirectToAction("Products");
        }

        // GET: Supplier/EditProduct/1
        public async Task<IActionResult> EditProduct(int id)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                var response = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierProducts/{id}");

                var product = System.Text.Json.JsonSerializer
                    .Deserialize<System.Text.Json.JsonElement>(response);

                // Check product ownership
                if (product.GetProperty("supplierId").GetInt32()
                    != supplierId.Value)
                {
                    return NotFound();
                }

                var model = new SupplierProductViewModel
                {
                    ProductName = product.GetProperty("productName").GetString() ?? "",
                    Category = product.TryGetProperty("category", out var category)
                        ? category.GetString()
                        : null,
                    Description = product.TryGetProperty("description", out var description)
                        ? description.GetString()
                        : null,
                    Unit = product.GetProperty("unit").GetString() ?? "",
                    UnitPrice = product.GetProperty("unitPrice").GetDecimal(),
                    AvailableStock = product.GetProperty("availableStock").GetDecimal(),
                    IsAvailable = product.TryGetProperty("isAvailable", out var available)
                        && available.GetBoolean()
                };

                ViewBag.ProductId = id;

                return View(model);
            }
            catch
            {
                TempData["Error"] = "Unable to load product details.";
                return RedirectToAction("Products");
            }
        }


        // POST: Supplier/EditProduct
        [HttpPost]
        public async Task<IActionResult> EditProduct(
            int id,
            SupplierProductViewModel model)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                ViewBag.ProductId = id;
                return View(model);
            }

            try
            {
                // Check that this product belongs to this supplier
                var response = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierProducts/{id}");

                var product = System.Text.Json.JsonSerializer
                    .Deserialize<System.Text.Json.JsonElement>(response);

                if (product.GetProperty("supplierId").GetInt32()
                    != supplierId.Value)
                {
                    return NotFound();
                }

                var updatedProduct = new
                {
                    model.ProductName,
                    model.Category,
                    model.Description,
                    model.Unit,
                    model.UnitPrice,
                    model.AvailableStock,
                    model.IsAvailable
                };

                await _api.PutAsync(
                    "Supplier",
                    $"api/SupplierProducts/{id}",
                    updatedProduct);

                TempData["Message"] = "Product updated successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to update product.";
            }

            return RedirectToAction("Products");
        }


        // POST: Supplier/DeleteProduct
        [HttpPost]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                // Check product ownership before deletion
                var response = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierProducts/{id}");

                var product = System.Text.Json.JsonSerializer
                    .Deserialize<System.Text.Json.JsonElement>(response);

                if (product.GetProperty("supplierId").GetInt32()
                    != supplierId.Value)
                {
                    return NotFound();
                }

                await _api.DeleteAsync(
                    "Supplier",
                    $"api/SupplierProducts/{id}");

                TempData["Message"] = "Product deleted successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to delete product.";
            }

            return RedirectToAction("Products");
        }

        public async Task<IActionResult> SupplyRequests()
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                // Get the logged-in supplier's details.
                string supplierJson = await _api.GetAsync(
                    "Supplier",
                    $"api/Suppliers/{supplierId}");

                using JsonDocument supplierDocument =
                    JsonDocument.Parse(supplierJson);

                string supplierDistrict = supplierDocument.RootElement
                    .GetProperty("district")
                    .GetString() ?? "";

                if (string.IsNullOrWhiteSpace(supplierDistrict))
                {
                    ViewBag.Requests = "[]";
                    ViewBag.ApiError = "Your district is not registered. Please update your supplier profile.";
                    return View();
                }

                // Get all supply requests from Farmer Service.
                string requestsJson = await _api.GetAsync(
                    "Farmer",
                    "api/SupplyRequests");

                using JsonDocument requestsDocument =
                    JsonDocument.Parse(requestsJson);

                // Keep only requests from the supplier's district.
                var matchingRequests = new List<JsonElement>();

                foreach (JsonElement request in
                         requestsDocument.RootElement.EnumerateArray())
                {
                    if (request.TryGetProperty(
                            "district", out JsonElement districtElement))
                    {
                        string requestDistrict =
                            districtElement.GetString() ?? "";

                        if (string.Equals(
                            supplierDistrict.Trim(),
                            requestDistrict.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                        {
                            matchingRequests.Add(request.Clone());
                        }
                    }
                }

                // Send filtered requests to the view.
                ViewBag.Requests = JsonSerializer.Serialize(matchingRequests);
            }
            catch (Exception ex)
            {
                ViewBag.Requests = "[]";
                ViewBag.ApiError = ex.Message;
            }

            return View();
        }

        public async Task<IActionResult> MyResponses()
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Responses = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierResponses/supplier/{supplierId}");
            }
            catch (Exception ex)
            {
                ViewBag.Responses = "[]";
                ViewBag.ApiError = ex.Message;
            }

            return View();
        }

        // GET: Supplier/EditResponse/1
        public async Task<IActionResult> EditResponse(int id)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                var responseJson = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierResponses/{id}");

                var response = System.Text.Json.JsonSerializer
                    .Deserialize<System.Text.Json.JsonElement>(responseJson);

                // Ownership check
                if (response.GetProperty("supplierId").GetInt32()
                    != supplierId.Value)
                {
                    return NotFound();
                }

                // Only pending responses can be edited
                string status = response.GetProperty("responseStatus").GetString()
                    ?? "Pending";

                if (status != "Pending")
                {
                    TempData["Error"] = "Only pending responses can be edited.";
                    return RedirectToAction("MyResponses");
                }

                var model = new SupplierResponseViewModel
                {
                    RequestId = response.GetProperty("requestId").GetInt32(),
                    OfferedPrice = response.GetProperty("offeredPrice").GetDecimal(),
                    AvailableQuantity = response.GetProperty("availableQuantity").GetDecimal(),
                    EstimatedDeliveryDays = response.GetProperty("estimatedDeliveryDays").GetInt32(),
                    DeliveryCharge = response.GetProperty("deliveryCharge").GetDecimal(),
                    ResponseMessage = response.TryGetProperty("responseMessage", out var message)
                        ? message.GetString()
                        : null
                };

                ViewBag.ResponseId = id;

                return View(model);
            }
            catch
            {
                TempData["Error"] = "Unable to load response details.";
                return RedirectToAction("MyResponses");
            }
        }


        // POST: Supplier/EditResponse
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditResponse(
            int id,
            SupplierResponseViewModel model)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                ViewBag.ResponseId = id;
                return View(model);
            }

            try
            {
                var responseJson = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierResponses/{id}");

                var response = System.Text.Json.JsonSerializer
                    .Deserialize<System.Text.Json.JsonElement>(responseJson);

                // Ownership check
                if (response.GetProperty("supplierId").GetInt32()
                    != supplierId.Value)
                {
                    return NotFound();
                }

                string status = response.GetProperty("responseStatus").GetString()
                    ?? "Pending";

                if (status != "Pending")
                {
                    TempData["Error"] = "Only pending responses can be edited.";
                    return RedirectToAction("MyResponses");
                }

                var updatedResponse = new
                {
                    model.OfferedPrice,
                    model.AvailableQuantity,
                    model.EstimatedDeliveryDays,
                    model.DeliveryCharge,
                    model.ResponseMessage,

                    // Keep response awaiting officer verification
                    ResponseStatus = "Pending"
                };

                await _api.PutAsync(
                    "Supplier",
                    $"api/SupplierResponses/{id}",
                    updatedResponse);

                TempData["Message"] = "Response updated successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to update response.";
            }

            return RedirectToAction("MyResponses");
        }


        // POST: Supplier/DeleteResponse
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteResponse(int id)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                var responseJson = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierResponses/{id}");

                var response = System.Text.Json.JsonSerializer
                    .Deserialize<System.Text.Json.JsonElement>(responseJson);

                // Ownership check
                if (response.GetProperty("supplierId").GetInt32()
                    != supplierId.Value)
                {
                    return NotFound();
                }

                string status = response.GetProperty("responseStatus").GetString()
                    ?? "Pending";

                // Only pending responses can be deleted
                if (status != "Pending")
                {
                    TempData["Error"] = "Only pending responses can be deleted.";
                    return RedirectToAction("MyResponses");
                }

                await _api.DeleteAsync(
                    "Supplier",
                    $"api/SupplierResponses/{id}");

                TempData["Message"] = "Response deleted successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to delete response.";
            }

            return RedirectToAction("MyResponses");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitResponse(
            SupplierResponseViewModel model)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid response details.";
                return RedirectToAction("SupplyRequests");
            }

            try
            {
                var supplierResponse = new
                {
                    SupplierId = supplierId.Value,
                    model.RequestId,
                    model.OfferedPrice,
                    model.AvailableQuantity,
                    model.EstimatedDeliveryDays,
                    model.DeliveryCharge,
                    model.ResponseMessage
                };

                await _api.PostAsync(
                    "Supplier",
                    "api/SupplierResponses",
                    supplierResponse);

                TempData["Message"] = "Response submitted.";
            }
            catch (Exception)
            {
                TempData["Error"] = "Unable to submit your response. Please try again.";
            }

            return RedirectToAction("SupplyRequests");
        }

        // GET: Supplier/MyOrders
        [HttpGet]
        public async Task<IActionResult> MyOrders()
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Orders = await _api.GetAsync(
                    "Farmer",
                    $"api/Orders/supplier/{supplierId}");
            }
            catch
            {
                ViewBag.Orders = "[]";
                ViewBag.ApiError = "Unable to load your orders. Please try again.";
            }

            return View();
        }



        // POST: Supplier/UpdateOrderStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(
            int id,
            string orderStatus)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                // Get this supplier's orders
                var ordersJson = await _api.GetAsync(
                    "Farmer",
                    $"api/Orders/supplier/{supplierId}");

                using var document = JsonDocument.Parse(ordersJson);

                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    TempData["Error"] = "Unable to read your orders.";
                    return RedirectToAction("MyOrders");
                }

                // Find the selected order
                JsonElement selectedOrder = default;
                bool ownsOrder = false;

                foreach (var order in document.RootElement.EnumerateArray())
                {
                    if (order.TryGetProperty("orderId", out var orderIdElement)
                        && orderIdElement.GetInt32() == id)
                    {
                        selectedOrder = order;
                        ownsOrder = true;
                        break;
                    }
                }

                if (!ownsOrder)
                {
                    TempData["Error"] = "Order not found.";
                    return RedirectToAction("MyOrders");
                }

                // Get the current order status
                string currentStatus =
                    selectedOrder.GetProperty("orderStatus").GetString()
                    ?? "";

                // Check the correct next status
                string expectedStatus = currentStatus switch
                {
                    "Confirmed" => "Processing",
                    "Processing" => "Dispatched",
                    "Dispatched" => "Delivered",
                    _ => ""
                };

                if (string.IsNullOrEmpty(expectedStatus)
                    || !string.Equals(
                        orderStatus,
                        expectedStatus,
                        StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Error"] =
                        "Invalid status update. Please follow the correct order process.";

                    return RedirectToAction("MyOrders");
                }

                // Update the order status through Farmer API
                var update = new
                {
                    OrderStatus = expectedStatus
                };

                await _api.PutAsync(
                    "Farmer",
                    $"api/Orders/{id}/status",
                    update);

                TempData["Message"] =
                    "Order status updated successfully.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to update order status. Please try again.";
            }

            return RedirectToAction("MyOrders");
        }

        // GET: Supplier/Notifications
        [HttpGet]
        public async Task<IActionResult> Notifications()
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Notifications = await _api.GetAsync(
                    "Supplier",
                    $"api/SupplierNotifications/supplier/{supplierId}");

            }
            catch
            {
                ViewBag.Notifications = "[]";
                ViewBag.ApiError =
                    "Unable to load notifications. Please try again.";
            }

            return View();
        }


        // POST: Supplier/MarkNotificationAsRead
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationAsRead(int id)
        {
            int? supplierId = GetSupplierId();

            if (supplierId == null)
                return RedirectToAction("Login", "Account");

            if (id <= 0)
            {
                TempData["Error"] = "Invalid notification.";
                return RedirectToAction("Notifications");
            }

            try
            {
                await _api.PutAsync(
                    "Supplier",
                    $"api/SupplierNotifications/supplier/{supplierId}/{id}/read",
                    new { });

                TempData["Message"] =
                    "Notification marked as read.";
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
