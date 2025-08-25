using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System.Data;
using System.IO;
using System.Text;
using System.Text.Json;
using static System.Net.Mime.MediaTypeNames;

namespace chatWithAI.Service
{
    public class AiGPTService
    {
        private readonly IHttpClientFactory _httpClient;
        private readonly AISettings _settings;

        public AiGPTService(IHttpClientFactory htpClient, IOptions<AISettings> settings)
        {
            _httpClient = htpClient;
            _settings = settings.Value;
        }

        public async Task<string> SendPromptToGPTAsync(dynamic prompt)
        {
            var payload = new
            {
                model = "o4-mini",
                messages = new[]
                {
                    new { role = "user", content = prompt }
                }
            };

            string payloadJson = JsonConvert.SerializeObject(payload);

            var request = new HttpRequestMessage(HttpMethod.Post, _settings.BaseUrl)
            {
                Content = new StringContent(payloadJson, Encoding.UTF8, "application/json"),
            };
            request.Headers.Add(
                "api-key",
                _settings.ApiKey
            );

            var httpClient = _httpClient.CreateClient("AIClient");

            try
            {
                var response = await httpClient.SendAsync(request);
                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();
                dynamic jsonResponse = JsonConvert.DeserializeObject<dynamic>(responseContent);

                string fullResponse = jsonResponse.choices[0].message.content.ToString();
                return fullResponse;
            }

            catch (HttpRequestException ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public async IAsyncEnumerable<string> SendPromptToGeminiAI(string prompt)
        {
            var payload = new
            {
                model = "gemini-2.0-flash",
                messages = new[]
                {
                    new { role = "user", content = prompt }
                },
                stream = true,
            };

            string payloadJson = JsonConvert.SerializeObject(payload);
            var request = new HttpRequestMessage(HttpMethod.Post, _settings.GeminiBaseURL);

            request.Headers.Add("Authorization",$"Bearer {_settings.GeminiKey}");
            request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");

            var httpClient = _httpClient.CreateClient("AIClient");
            var response = await httpClient.SendAsync(request);
            var res = response.IsSuccessStatusCode;

            var responseContent = await response.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(responseContent);

            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var jsonPart = line.Substring("data:".Length).Trim();

                if (jsonPart == "[DONE]")
                    yield break;

                using var jsonDoc = JsonDocument.Parse(jsonPart);

                if (jsonDoc.RootElement.TryGetProperty("choices", out var choices)) 
                {
                    if (choices[0].GetProperty("delta").TryGetProperty("content", out var deltaText))
                    {
                        var text = deltaText.GetString();
                        if (!string.IsNullOrEmpty(text))
                            yield return text;
                    }
                }
            }
        }
    }
}
