
using System.Security.Claims;
using System.Text.Json;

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
    public class FinancialTransactionsController : ControllerBase
    {
        private readonly AdminDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ActivityLogger _activityLogger;

        public FinancialTransactionsController(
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
                return adminId;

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

        // Retrieve an order from the Farmer API.
        private async Task<(OrderInfo? Order, int StatusCode, string Message)>
            GetOrderFromFarmerApi(int orderId)
        {
            string? apiUrl =
                _configuration["ApiSettings:FarmerApi"];

            if (string.IsNullOrWhiteSpace(apiUrl) ||
                !Uri.TryCreate(apiUrl, UriKind.Absolute, out var baseUri))
            {
                return (
                    null,
                    500,
                    "The Farmer API URL is missing or invalid."
                );
            }

            using var client = CreateAuthorizedClient(baseUri);

            using var response = await client.GetAsync(
                $"api/Orders/{orderId}");

            string responseBody =
                await response.Content.ReadAsStringAsync();

            if (response.StatusCode ==
                System.Net.HttpStatusCode.NotFound)
            {
                return (
                    null,
                    404,
                    "The requested order was not found."
                );
            }

            if (!response.IsSuccessStatusCode)
            {
                return (
                    null,
                    502,
                    "Unable to retrieve the order from the Farmer API."
                );
            }

            var order = JsonSerializer.Deserialize<OrderInfo>(
                responseBody,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (order == null ||
                order.OrderId <= 0 ||
                order.TotalAmount <= 0)
            {
                return (
                    null,
                    502,
                    "The Farmer API returned invalid order information."
                );
            }

            return (order, 200, "Order retrieved successfully.");
        }

        // GET: api/FinancialTransactions
        // Admin can view all financial transactions.
        [HttpGet]
        public async Task<IActionResult> GetAllTransactions()
        {
            var transactions = await _context.FinancialTransactions
                .AsNoTracking()
                .OrderByDescending(x => x.PaymentDate)
                .ToListAsync();

            return Ok(transactions);
        }

        // GET: api/FinancialTransactions/5
        // Admin can view one financial transaction.
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTransaction(int id)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    message = "Invalid transaction ID."
                });

            var transaction =
                await _context.FinancialTransactions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.FinancialTransactionId == id);

            if (transaction == null)
                return NotFound(new
                {
                    message = "Financial transaction not found."
                });

            return Ok(transaction);
        }

        // GET: api/FinancialTransactions/order/5
        // View transactions belonging to one order.
        [HttpGet("order/{orderId}")]
        public async Task<IActionResult> GetTransactionsByOrder(
            int orderId)
        {
            if (orderId <= 0)
                return BadRequest(new
                {
                    message = "Invalid order ID."
                });

            var transactions =
                await _context.FinancialTransactions
                    .AsNoTracking()
                    .Where(x => x.OrderId == orderId)
                    .OrderByDescending(x => x.PaymentDate)
                    .ToListAsync();

            return Ok(transactions);
        }

        // POST: api/FinancialTransactions
        // Create a new pending financial transaction.
        [HttpPost]
        public async Task<IActionResult> CreateTransaction(
            [FromBody] CreateFinancialTransactionRequest request)
        {
            if (request == null)
                return BadRequest(new
                {
                    message = "Transaction details are required."
                });

            if (request.OrderId <= 0)
                return BadRequest(new
                {
                    message = "A valid order ID is required."
                });

            if (request.Amount <= 0)
                return BadRequest(new
                {
                    message = "Payment amount must be greater than zero."
                });

            if (string.IsNullOrWhiteSpace(request.PaymentMethod))
                return BadRequest(new
                {
                    message = "Payment method is required."
                });

            if (request.PaymentMethod.Trim().Length > 30)
                return BadRequest(new
                {
                    message = "Payment method cannot exceed 30 characters."
                });

            try
            {
                // Retrieve the actual order from the Farmer API.
                var result = await GetOrderFromFarmerApi(
                    request.OrderId);

                if (result.Order == null)
                    return StatusCode(
                        result.StatusCode,
                        new { message = result.Message });

                var order = result.Order;

                // Calculate payments already reserved or completed.
                decimal existingPayments =
                    await _context.FinancialTransactions
                        .Where(x =>
                            x.OrderId == request.OrderId &&
                            (x.PaymentStatus == "Pending" ||
                             x.PaymentStatus == "Completed"))
                        .SumAsync(x => (decimal?)x.Amount) ?? 0;

                decimal remainingBalance =
                    order.TotalAmount - existingPayments;

                if (request.Amount > remainingBalance)
                {
                    return BadRequest(new
                    {
                        message = "Payment amount exceeds the remaining order balance.",
                        orderTotal = order.TotalAmount,
                        alreadyReserved = existingPayments,
                        remainingBalance
                    });
                }

                var transaction = new FinancialTransaction
                {
                    OrderId = order.OrderId,
                    FarmerId = order.FarmerId,
                    SupplierId = order.SupplierId,
                    Amount = request.Amount,
                    PaymentMethod = request.PaymentMethod.Trim(),
                    PaymentDate = DateTime.UtcNow,
                    PaymentStatus = "Pending",
                    ReferenceNumber =
                        request.ReferenceNumber?.Trim(),
                    Description = request.Description?.Trim(),
                    CreatedAt = DateTime.UtcNow
                };

                _context.FinancialTransactions.Add(transaction);

                await _context.SaveChangesAsync();

                await _activityLogger.LogActivityAsync(
                    GetCurrentAdminId(),
                    "Admin",
                    "Financial Transaction Creation",
                    $"Admin created a pending payment transaction for Order ID {transaction.OrderId}. Amount: {transaction.Amount}."
                );

                return CreatedAtAction(
                    nameof(GetTransaction),
                    new { id = transaction.FinancialTransactionId },
                    transaction
                );
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    message = "Unable to connect to the Farmer API."
                });
            }
            catch (JsonException)
            {
                return StatusCode(502, new
                {
                    message = "The Farmer API returned an invalid response."
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    message = "The Farmer API request timed out."
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, new
                {
                    message = "Unable to save the financial transaction."
                });
            }
        }

        // PUT: api/FinancialTransactions/5/status
        // Update the payment status.
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdatePaymentStatus(
            int id,
            [FromBody] UpdatePaymentStatusRequest request)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    message = "Invalid transaction ID."
                });

            if (request == null ||
                string.IsNullOrWhiteSpace(request.PaymentStatus))
            {
                return BadRequest(new
                {
                    message = "Payment status is required."
                });
            }

            string newStatus = request.PaymentStatus.Trim();

            if (!newStatus.Equals("Pending",
                    StringComparison.OrdinalIgnoreCase) &&
                !newStatus.Equals("Completed",
                    StringComparison.OrdinalIgnoreCase) &&
                !newStatus.Equals("Failed",
                    StringComparison.OrdinalIgnoreCase) &&
                !newStatus.Equals("Refunded",
                    StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = "Payment status must be Pending, Completed, Failed or Refunded."
                });
            }

            var transaction =
                await _context.FinancialTransactions
                    .FirstOrDefaultAsync(
                        x => x.FinancialTransactionId == id);

            if (transaction == null)
                return NotFound(new
                {
                    message = "Financial transaction not found."
                });

            string currentStatus = transaction.PaymentStatus;

            if (currentStatus.Equals(
                newStatus,
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = "The transaction already has this payment status."
                });
            }

            // Only allow valid payment status transitions.
            bool validTransition =
                (currentStatus == "Pending" &&
                 (newStatus.Equals("Completed",
                      StringComparison.OrdinalIgnoreCase) ||
                  newStatus.Equals("Failed",
                      StringComparison.OrdinalIgnoreCase))) ||
                (currentStatus == "Completed" &&
                 newStatus.Equals("Refunded",
                      StringComparison.OrdinalIgnoreCase));

            if (!validTransition)
            {
                return BadRequest(new
                {
                    message = "This payment status transition is not allowed."
                });
            }

            try
            {
                // Check the order balance before reserving or completing payment.
                if (newStatus.Equals("Pending",
                        StringComparison.OrdinalIgnoreCase) ||
                    newStatus.Equals("Completed",
                        StringComparison.OrdinalIgnoreCase))
                {
                    var result = await GetOrderFromFarmerApi(
                        transaction.OrderId);

                    if (result.Order == null)
                        return StatusCode(
                            result.StatusCode,
                            new { message = result.Message });

                    var order = result.Order;

                    decimal otherPayments =
                        await _context.FinancialTransactions
                            .Where(x =>
                                x.OrderId == transaction.OrderId &&
                                x.FinancialTransactionId != id &&
                                (x.PaymentStatus == "Pending" ||
                                 x.PaymentStatus == "Completed"))
                            .SumAsync(x => (decimal?)x.Amount) ?? 0;

                    decimal availableBalance =
                        order.TotalAmount - otherPayments;

                    if (transaction.Amount > availableBalance)
                    {
                        return BadRequest(new
                        {
                            message = "This payment exceeds the remaining order balance.",
                            remainingBalance = availableBalance
                        });
                    }
                }

                transaction.PaymentStatus =
                    newStatus.Equals("Pending",
                        StringComparison.OrdinalIgnoreCase)
                        ? "Pending"
                        : newStatus.Equals("Completed",
                            StringComparison.OrdinalIgnoreCase)
                            ? "Completed"
                            : newStatus.Equals("Failed",
                                StringComparison.OrdinalIgnoreCase)
                                ? "Failed"
                                : "Refunded";

                await _context.SaveChangesAsync();

                await _activityLogger.LogActivityAsync(
                    GetCurrentAdminId(),
                    "Admin",
                    "Financial Payment Status Update",
                    $"Admin changed transaction ID {transaction.FinancialTransactionId} from {currentStatus} to {transaction.PaymentStatus}."
                );

                return Ok(new
                {
                    message = "Payment status updated successfully.",
                    transaction
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    message = "Unable to connect to the Farmer API."
                });
            }
            catch (JsonException)
            {
                return StatusCode(502, new
                {
                    message = "The Farmer API returned an invalid response."
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    message = "The Farmer API request timed out."
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, new
                {
                    message = "Unable to update the payment status."
                });
            }
        }

        // Model used to receive order information from the Farmer API.
        private class OrderInfo
        {
            public int OrderId { get; set; }

            public int FarmerId { get; set; }

            public int SupplierId { get; set; }

            public decimal TotalAmount { get; set; }
        }
    }
}
