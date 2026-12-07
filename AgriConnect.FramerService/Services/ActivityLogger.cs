using System.Net.Http.Json;

namespace AgriConnect.FramerService.Services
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
                    _configuration["ApiSettings:AdminApi"];

                if (string.IsNullOrWhiteSpace(adminApi))
                {
                    Console.WriteLine("Admin API URL is missing.");
                    return;
                }

                using var client = _httpClientFactory.CreateClient();

                client.BaseAddress = new Uri(adminApi);

                var activity = new
                {
                    UserId = userId,
                    UserRole = userRole,
                    ActivityType = activityType,
                    ActivityDescription = description
                };

                var response = await client.PostAsJsonAsync(
                    "api/SystemActivityLogs",
                    activity);

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine(
                        "Activity logging failed: " +
                        response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                // Activity logging must not interrupt the main operation.
                Console.WriteLine(
                    "Activity logging error: " + ex.Message);
            }
        }
    }
}