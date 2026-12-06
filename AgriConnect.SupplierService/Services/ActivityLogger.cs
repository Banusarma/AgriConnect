using System.Net.Http.Json;

namespace AgriConnect.SupplierService.Services
{
    public class ActivityLogger
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public ActivityLogger(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task LogActivityAsync(
            int? userId,
            string userRole,
            string activityType,
            string description)
        {
            try
            {
                string? adminApi =
                    _configuration["AdminApi"];

                if (!Uri.TryCreate(
                    adminApi, UriKind.Absolute, out Uri? adminUri))
                {
                    Console.WriteLine("Admin API address is missing or invalid.");
                    return;
                }

                using var client = _httpClientFactory.CreateClient();
                client.BaseAddress = adminUri;

                var activity = new
                {
                    UserId = userId,
                    UserRole = userRole,
                    ActivityType = activityType,
                    ActivityDescription = description
                };

                var response = await client.PostAsJsonAsync(
                    "api/SystemActivityLogs", activity);

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine(
                        $"Activity logging failed: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                // Logging must not interrupt the main operation.
                Console.WriteLine($"Activity logging error: {ex.Message}");
            }
        }
    }
}