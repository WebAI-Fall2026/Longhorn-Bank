using System.Text;
using System.Text.Json;

namespace LonghornBank.Services
{
    public class GeminiService : IGeminiService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _configuration;

        private const string Model = "gemini-3.6-flash";

        public GeminiService(
            HttpClient http,
            IConfiguration configuration)
        {
            _http = http;
            _configuration = configuration;
        }

        public async Task<string> GetResponseAsync(string prompt)
        {
            string? apiKey =
                _configuration["Gemini:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Gemini API key is not configured.");
            }

            string url =
                $"https://generativelanguage.googleapis.com/v1beta/models/{Model}:generateContent";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                }
            };

            string json = JsonSerializer.Serialize(requestBody);

            using var request = new HttpRequestMessage(
                HttpMethod.Post, url);

            request.Headers.Add("x-goog-api-key", apiKey);

            request.Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            using var response = await _http.SendAsync(request);

            string responseText =
                await response.Content.ReadAsStringAsync();

            response.EnsureSuccessStatusCode();

            using JsonDocument document =
                JsonDocument.Parse(responseText);

            JsonElement candidates =
                document.RootElement.GetProperty("candidates");

            if (candidates.GetArrayLength() == 0)
            {
                throw new InvalidOperationException(
                    "Gemini did not return a usable response.");
            }

            return candidates[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString()
                ?? throw new InvalidOperationException(
                    "Gemini returned an empty response.");
        }
    }
}
