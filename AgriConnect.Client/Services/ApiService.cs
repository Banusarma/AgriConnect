
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;

namespace AgriConnect.Client.Services
{
    public class ApiService
    {
        private readonly IHttpClientFactory _factory;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApiService(
             IHttpClientFactory factory,
             IConfiguration configuration,
             IHttpContextAccessor httpContextAccessor)
        {
            _factory = factory;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
        }

        // Create HTTP client for the selected API.
        private HttpClient GetClient(string service)
        {
            string key = service + "Api";

            string? address =
                _configuration[$"ApiSettings:{key}"];

            if (!Uri.TryCreate(
                address,
                UriKind.Absolute,
                out Uri? apiUri))
            {
                throw new InvalidOperationException(
                    "API address is missing or invalid: " + key);
            }

            if (apiUri.Scheme != Uri.UriSchemeHttp &&
                apiUri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(
                    "API address must use HTTP or HTTPS: " + key);
            }

            var client = _factory.CreateClient();

            client.BaseAddress = apiUri;

            // Attach JWT token from the current session.
            string? token = _httpContextAccessor.HttpContext?
                .Session.GetString("JwtToken");

            if (!string.IsNullOrWhiteSpace(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        // Read API response and handle errors.
        private async Task<string> ReadResponseAsync(
            HttpResponseMessage response)
        {
            string responseText =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"API Error: {(int)response.StatusCode} - {responseText}",
                    null,
                    response.StatusCode);
            }

            return responseText;
        }

        // GET request
        public async Task<string> GetAsync(
            string service,
            string endpoint)
        {
            var client = GetClient(service);

            using var response =
                await client.GetAsync(endpoint);

            return await ReadResponseAsync(response);
        }

        // POST request
        public async Task<string> PostAsync(
            string service,
            string endpoint,
            object data)
        {
            var client = GetClient(service);

            string json = JsonSerializer.Serialize(data);

            using var content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            using var response =
                await client.PostAsync(endpoint, content);

            return await ReadResponseAsync(response);
        }

        // PUT request
        public async Task<string> PutAsync(
            string service,
            string endpoint,
            object data)
        {
            var client = GetClient(service);

            string json = JsonSerializer.Serialize(data);

            using var content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            using var response =
                await client.PutAsync(endpoint, content);

            return await ReadResponseAsync(response);
        }

        // DELETE request
        public async Task<string> DeleteAsync(
            string service,
            string endpoint)
        {
            var client = GetClient(service);

            using var response =
                await client.DeleteAsync(endpoint);

            return await ReadResponseAsync(response);
        }

        // Check whether a POST request was successful.
        public async Task<bool> IsSuccessful(
            string service,
            string endpoint,
            object data)
        {
            var result = await PostWithStatusAsync(
                service,
                endpoint,
                data);

            return result.Success;
        }

        // POST request with success status and response content.
        public async Task<(bool Success, string Content)> PostWithStatusAsync(
            string service,
            string endpoint,
            object data)
        {
            var client = GetClient(service);

            string json = JsonSerializer.Serialize(data);

            using var content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            using var response =
                await client.PostAsync(endpoint, content);

            string responseText =
                await response.Content.ReadAsStringAsync();

            return (
                response.IsSuccessStatusCode,
                responseText
            );
        }
    }
}
