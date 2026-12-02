
using AgriConnect.Client.Models;
using AgriConnect.Client.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AgriConnect.Client.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApiService _api;

        public AccountController(ApiService api)
        {
            _api = api;
        }

        // GET: Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string service = model.Role switch
            {
                "Farmer" => "Farmer",
                "Supplier" => "Supplier",
                "Officer" => "Officer",
                "Admin" => "Admin",
                _ => ""
            };

            if (string.IsNullOrEmpty(service))
            {
                ModelState.AddModelError("", "Invalid role.");
                return View(model);
            }

            string endpoint = service switch
            {
                "Farmer" => "api/Farmers/login",
                "Supplier" => "api/Suppliers/login",
                "Officer" => "api/AgricultureOfficers/login",
                "Admin" => "api/Administrators/login",
                _ => ""
            };

            try
            {
                // Send login request to the selected API.
                var result = await _api.PostWithStatusAsync(
                    service,
                    endpoint,
                    new
                    {
                        model.Email,
                        model.Password
                    });

                if (!result.Success)
                {
                    ModelState.AddModelError(
                        "",
                        "Invalid email or password.");

                    return View(model);
                }

                using var document =
                    JsonDocument.Parse(result.Content);

                var data = document.RootElement;

                // Read JWT token.
                if (!data.TryGetProperty("token", out var tokenValue) ||
                    tokenValue.ValueKind != JsonValueKind.String)
                {
                    ModelState.AddModelError(
                        "",
                        "Login service did not return an authentication token.");

                    return View(model);
                }

                string? token = tokenValue.GetString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    ModelState.AddModelError(
                        "",
                        "Authentication token is empty.");

                    return View(model);
                }

                // Identify response properties.
                string idProperty = service switch
                {
                    "Farmer" => "farmerId",
                    "Supplier" => "supplierId",
                    "Officer" => "officerId",
                    "Admin" => "adminId",
                    _ => ""
                };

                string nameProperty = service switch
                {
                    "Farmer" => "fullName",
                    "Supplier" => "companyName",
                    "Officer" => "fullName",
                    "Admin" => "fullName",
                    _ => ""
                };

                // Read user ID and name.
                if (!data.TryGetProperty(idProperty, out var idValue) ||
                    !idValue.TryGetInt32(out int userId) ||
                    userId <= 0)
                {
                    ModelState.AddModelError(
                        "",
                        "Unable to read the user ID from the login response.");

                    return View(model);
                }

                if (!data.TryGetProperty(nameProperty, out var nameValue) ||
                    nameValue.ValueKind != JsonValueKind.String)
                {
                    ModelState.AddModelError(
                        "",
                        "Unable to read the user name from the login response.");

                    return View(model);
                }

                string fullName =
                    nameValue.GetString() ?? model.Email;

                // Clear previous session information.
                HttpContext.Session.Clear();

                // Store JWT token in server-side session.
                HttpContext.Session.SetString(
                    "JwtToken",
                    token);

                // Store logged-in user information.
                HttpContext.Session.SetInt32(
                    "UserId",
                    userId);

                HttpContext.Session.SetString(
                    "UserRole",
                    service);

                HttpContext.Session.SetString(
                    "UserName",
                    fullName);

                // Redirect to the appropriate dashboard.
                return RedirectToAction(
                    "Dashboard",
                    service);
            }
            catch (JsonException)
            {
                ModelState.AddModelError(
                    "",
                    "The login service returned an invalid response.");

                return View(model);
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to connect to the login service.");

                return View(model);
            }
            catch
            {
                ModelState.AddModelError(
                    "",
                    "An unexpected error occurred. Please try again.");

                return View(model);
            }
        }

        // GET: Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterFarmerViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var result = await _api.PostWithStatusAsync(
                    "Farmer",
                    "api/Farmers",
                    model);

                if (result.Success)
                {
                    TempData["Message"] =
                        "Registration successful. Please log in.";

                    return RedirectToAction("Login");
                }

                ModelState.AddModelError(
                    "",
                    "Registration failed. Please check your details.");
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to connect to the server. Please try again.");
            }
            catch
            {
                ModelState.AddModelError(
                    "",
                    "An unexpected error occurred during registration.");
            }

            return View(model);
        }

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction(
                "Index",
                "Home");
        }
    }
}
