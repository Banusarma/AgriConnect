
using AgriConnect.FramerService.Data;
using AgriConnect.FramerService.DTOs;
using AgriConnect.FramerService.Models;
using AgriConnect.FramerService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;

namespace AgriConnect.FramerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly FarmerDbContext _context;
        private readonly HttpClient _supplierHttpClient;
        private readonly JwtTokenService _jwtTokenService;

        public OrdersController(
            FarmerDbContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            JwtTokenService jwtTokenService)
        {
            _context = context;
            _jwtTokenService = jwtTokenService;

            _supplierHttpClient =
                httpClientFactory.CreateClient();

            string? supplierApi =
                configuration["ApiSettings:SupplierApi"];

            if (!Uri.TryCreate(
                supplierApi,
                UriKind.Absolute,
                out Uri? supplierUri) ||
                (supplierUri.Scheme != Uri.UriSchemeHttp &&
                 supplierUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException(
                    "Supplier API address is missing or invalid.");
            }

            _supplierHttpClient.BaseAddress = supplierUri;
        }

        // Get authenticated user ID from JWT.
        private int? GetCurrentUserId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id) && id > 0)
                return id;

            return null;
        }

        // POST: api/Orders
        // Only the Farmer who owns the request can create an order.
        [Authorize(Roles = "Farmer")]
        [HttpPost]
        public async Task<IActionResult> CreateOrder(
            [FromBody] CreateOrderRequest request)
        {
            int? farmerId = GetCurrentUserId();

            if (farmerId == null)
                return Forbid();

            if (request.FarmerId != farmerId.Value)
                return Forbid();

            if (request.RequestId <= 0 || request.ResponseId <= 0)
            {
                return BadRequest(
                    "Invalid supply request or quotation ID.");
            }

            // Find the farmer's supply request.
            var supplyRequest = await _context.SupplyRequests
                .FirstOrDefaultAsync(r =>
                    r.RequestId == request.RequestId &&
                    r.FarmerId == farmerId.Value);

            if (supplyRequest == null)
            {
                return NotFound(
                    "Supply request not found for this farmer.");
            }

            var farmerIsActive = await _context.Farmers
                .AnyAsync(f =>
                    f.FarmerId == farmerId.Value &&
                    f.IsActive);

            if (!farmerIsActive)
                return Forbid();

            // Check whether this request already has an order.
            bool orderExists = await _context.Orders
                .AnyAsync(o => o.RequestId == request.RequestId);

            if (orderExists)
            {
                return Conflict(
                    "An order has already been created for this request.");
            }

            // Retrieve the selected supplier quotation.
            SupplierResponseData? quotation;

            try
            {
                using var quotationRequest =
                    new HttpRequestMessage(
                        HttpMethod.Get,
                        $"api/SupplierResponses/{request.ResponseId}");

                // Forward the authenticated Farmer JWT.
                string authorizationHeader =
                    Request.Headers.Authorization.ToString();

                if (string.IsNullOrWhiteSpace(authorizationHeader))
                    return Unauthorized();

                quotationRequest.Headers.TryAddWithoutValidation(
                    "Authorization",
                    authorizationHeader);

                using var response =
                    await _supplierHttpClient.SendAsync(
                        quotationRequest);

                if (response.StatusCode ==
                    HttpStatusCode.NotFound)
                {
                    return NotFound(
                        "Supplier quotation not found.");
                }

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    return Unauthorized(
                        "Supplier API authentication failed.");
                }

                if (response.StatusCode ==
                    HttpStatusCode.Forbidden)
                {
                    return Forbid();
                }

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(
                        503,
                        "Unable to retrieve the supplier quotation.");
                }

                quotation =
                    await response.Content
                        .ReadFromJsonAsync<SupplierResponseData>();
            }
            catch (HttpRequestException)
            {
                return StatusCode(
                    503,
                    "Unable to connect to Supplier API.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "Supplier API request timed out.");
            }

            if (quotation == null)
            {
                return NotFound("Supplier quotation not found.");
            }

            if (quotation.ResponseId != request.ResponseId ||
                quotation.RequestId != request.RequestId)
            {
                return BadRequest(
                    "The selected quotation does not belong to this request.");
            }

            // Only approved quotations can be selected.
            if (!string.Equals(
                quotation.ResponseStatus,
                "Verified",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(
                    "Only verified supplier quotations can be selected.");
            }

            // Check supplier's available quantity.
            if (quotation.AvailableQuantity <
                supplyRequest.Quantity)
            {
                return BadRequest(
                    "The supplier does not have enough available quantity.");
            }

            // Calculate the order amount.
            decimal totalAmount =
                (supplyRequest.Quantity * quotation.OfferedPrice)
                + quotation.DeliveryCharge;

            // Create the order.
            var order = new Order
            {
                RequestId = supplyRequest.RequestId,
                ResponseId = quotation.ResponseId,
                FarmerId = supplyRequest.FarmerId,
                SupplierId = quotation.SupplierId,
                ProductName = supplyRequest.ProductName,
                Quantity = supplyRequest.Quantity,
                Unit = supplyRequest.Unit,
                DeliveryLocation = supplyRequest.DeliveryLocation,
                PreferredDate = supplyRequest.PreferredDate,
                PricePerUnit = quotation.OfferedPrice,
                DeliveryCharge = quotation.DeliveryCharge,
                TotalAmount = totalAmount,
                OrderStatus = "Confirmed",
                CreatedAt = DateTime.UtcNow
            };

            _context.Orders.Add(order);

            await _context.SaveChangesAsync();

            // Create an authenticated internal notification request.
            bool supplierNotificationSent =
                await SendSupplierNotificationAsync(
                    order.SupplierId,
                    order.OrderId,
                    $"A new order #{order.OrderId} has been confirmed by a farmer.");

            return CreatedAtAction(
                nameof(GetOrderById),
                new { id = order.OrderId },
                new
                {
                    Message = "Order confirmed successfully.",
                    Order = order,
                    SupplierNotificationSent =
                        supplierNotificationSent
                });
        }

        // GET: api/Orders
        // Only Admin can view all orders.
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllOrders()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return Ok(orders);
        }


        // GET: api/Orders/5
        // Authorized users can view an order according to ownership.
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid order ID.");

            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
                return NotFound("Order not found.");

            if (User.IsInRole("Farmer") &&
                GetCurrentUserId() != order.FarmerId)
            {
                return Forbid();
            }

            if (User.IsInRole("Supplier") &&
                GetCurrentUserId() != order.SupplierId)
            {
                return Forbid();
            }

            return Ok(order);
        }

        // GET: api/Orders/farmer/1
        // Farmer can only view their own orders.
        [Authorize(Roles = "Farmer,Officer,Admin")]
        [HttpGet("farmer/{farmerId}")]
        public async Task<IActionResult> GetOrdersByFarmer(
            int farmerId)
        {
            if (farmerId <= 0)
                return BadRequest("Invalid farmer ID.");

            if (User.IsInRole("Farmer") &&
                GetCurrentUserId() != farmerId)
            {
                return Forbid();
            }

            var orders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.FarmerId == farmerId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return Ok(orders);
        }

        // GET: api/Orders/supplier/1
        // Supplier can only view their own orders.
        [Authorize(Roles = "Supplier,Officer,Admin")]
        [HttpGet("supplier/{supplierId}")]
        public async Task<IActionResult> GetOrdersBySupplier(
            int supplierId)
        {
            if (supplierId <= 0)
                return BadRequest("Invalid supplier ID.");

            if (User.IsInRole("Supplier") &&
                GetCurrentUserId() != supplierId)
            {
                return Forbid();
            }

            var orders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.SupplierId == supplierId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return Ok(orders);
        }

        // PUT: api/Orders/5/status
        // Only the supplier responsible for the order or Admin
        // can update the delivery status.
        [Authorize(Roles = "Supplier,Admin")]
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateOrderStatus(
            int id,
            [FromBody] UpdateOrderStatusRequest request)
        {
            if (id <= 0)
                return BadRequest("Invalid order ID.");

            if (request == null ||
                string.IsNullOrWhiteSpace(request.OrderStatus))
            {
                return BadRequest("Order status is required.");
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
                return NotFound("Order not found.");

            // Suppliers can only update their own orders.
            if (User.IsInRole("Supplier") &&
                GetCurrentUserId() != order.SupplierId)
            {
                return Forbid();
            }

            string currentStatus = order.OrderStatus;
            string requestedStatus = request.OrderStatus.Trim();

            string? newStatus = null;

            if (currentStatus.Equals(
                    "Confirmed",
                    StringComparison.OrdinalIgnoreCase) &&
                requestedStatus.Equals(
                    "Processing",
                    StringComparison.OrdinalIgnoreCase))
            {
                newStatus = "Processing";
            }
            else if (currentStatus.Equals(
                         "Processing",
                         StringComparison.OrdinalIgnoreCase) &&
                     requestedStatus.Equals(
                         "Dispatched",
                         StringComparison.OrdinalIgnoreCase))
            {
                newStatus = "Dispatched";
            }
            else if (currentStatus.Equals(
                         "Dispatched",
                         StringComparison.OrdinalIgnoreCase) &&
                     requestedStatus.Equals(
                         "Delivered",
                         StringComparison.OrdinalIgnoreCase))
            {
                newStatus = "Delivered";
            }

            if (newStatus == null)
            {
                return BadRequest(
                    "Invalid order status update.");
            }

            // Update order status.
            order.OrderStatus = newStatus;

            // Create farmer notification.
            var notification = new Notification
            {
                FarmerId = order.FarmerId,
                OrderId = order.OrderId,
                Message =
                    $"Your order #{order.OrderId} is now {newStatus}.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.Notifications.Add(notification);

            // Save order and farmer notification together.
            await _context.SaveChangesAsync();

            // Notify supplier through its own service.
            bool supplierNotificationSent =
                await SendSupplierNotificationAsync(
                    order.SupplierId,
                    order.OrderId,
                    $"Order #{order.OrderId} is now {newStatus}.");

            return Ok(new
            {
                Message =
                    "Order status and notification updated successfully.",
                OrderId = order.OrderId,
                OrderStatus = order.OrderStatus,
                SupplierNotificationSent =
                    supplierNotificationSent
            });
        }

        // Send an authenticated internal notification
        // to Supplier Service.
        private async Task<bool> SendSupplierNotificationAsync(
            int supplierId,
            int orderId,
            string message)
        {
            try
            {
                var notificationRequest = new
                {
                    SupplierId = supplierId,
                    OrderId = orderId,
                    Message = message
                };

                // Create a service-to-service token.
                string serviceToken =
                    _jwtTokenService.GenerateToken(
                        0,
                        "FarmerService",
                        "InternalService");

                using var httpRequest =
                    new HttpRequestMessage(
                        HttpMethod.Post,
                        "api/SupplierNotifications");

                httpRequest.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        serviceToken);

                httpRequest.Content =
                    JsonContent.Create(notificationRequest);

                using var response =
                    await _supplierHttpClient.SendAsync(httpRequest);

                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (TaskCanceledException)
            {
                return false;
            }
        }

        // Supplier quotation data received from Supplier API.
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
    }
}
