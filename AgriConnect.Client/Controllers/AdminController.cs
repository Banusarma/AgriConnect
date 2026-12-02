
using AgriConnect.Client.Models;
using AgriConnect.Client.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.Client.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApiService _api;

        public AdminController(ApiService api)
        {
            _api = api;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        public IActionResult Dashboard()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ViewBag.Name = HttpContext.Session.GetString("UserName");

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Users = await _api.GetAsync(
                    "Admin",
                    "api/UserManagement");
            }
            catch
            {
                ViewBag.Users = "[]";
                ViewBag.ApiError =
                    "Unable to load user records. Please try again.";
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser(
            UserManagementViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Please enter valid information for all required fields.";

                return RedirectToAction(nameof(Users));
            }

            try
            {
                await _api.PostAsync(
                    "Admin",
                    "api/UserManagement",
                    model);

                TempData["Message"] =
                    "User record created successfully.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to create the user record. Please check the information and try again.";
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpGet]
        public async Task<IActionResult> ActivityLogs()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Logs = await _api.GetAsync(
                    "Admin",
                    "api/SystemActivityLogs");
            }
            catch
            {
                ViewBag.Logs = "[]";
                ViewBag.ApiError =
                    "Unable to load activity logs. Please try again.";
            }

            return View();
        }
        [HttpGet]
        public async Task<IActionResult> Orders()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Orders = await _api.GetAsync(
                    "Farmer",
                    "api/Orders");
            }
            catch
            {
                ViewBag.Orders = "[]";
                ViewBag.ApiError =
                    "Unable to load order records. Please try again.";
            }

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> FinancialTransactions()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Transactions = await _api.GetAsync(
                    "Admin",
                    "api/FinancialTransactions");
            }
            catch
            {
                ViewBag.Transactions = "[]";
                ViewBag.ApiError =
                    "Unable to load financial transactions. Please try again.";
            }

            return View();
        }
        // POST: Admin/CreateFinancialTransaction
        [HttpPost]
        public async Task<IActionResult> CreateFinancialTransaction(
            int orderId,
            decimal amount,
            string paymentMethod,
            string? referenceNumber,
            string? description)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (orderId <= 0 || amount <= 0 ||
                string.IsNullOrWhiteSpace(paymentMethod))
            {
                TempData["Error"] = "Please enter valid payment information.";
                return RedirectToAction(nameof(FinancialTransactions));
            }

            var request = new
            {
                OrderId = orderId,
                Amount = amount,
                PaymentMethod = paymentMethod,
                ReferenceNumber = referenceNumber,
                Description = description
            };

            try
            {
                await _api.PostAsync(
                    "Admin",
                    "api/FinancialTransactions",
                    request);

                TempData["Message"] =
                    "Financial transaction created successfully.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to create the transaction. Check the order ID and remaining balance.";
            }

            return RedirectToAction(nameof(FinancialTransactions));
        }

        // POST: Admin/UpdatePaymentStatus
        [HttpPost]
        public async Task<IActionResult> UpdatePaymentStatus(
            int id,
            string paymentStatus)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (id <= 0 || string.IsNullOrWhiteSpace(paymentStatus))
            {
                TempData["Error"] = "Invalid transaction or payment status.";
                return RedirectToAction(nameof(FinancialTransactions));
            }

            var request = new
            {
                PaymentStatus = paymentStatus
            };

            try
            {
                await _api.PutAsync(
                    "Admin",
                    $"api/FinancialTransactions/{id}/status",
                    request);

                TempData["Message"] =
                    "Payment status updated successfully.";
            }
            catch
            {
                TempData["Error"] =
                    "Unable to update payment status. Check the allowed status transitions.";
            }

            return RedirectToAction(nameof(FinancialTransactions));
        }
    }
}
