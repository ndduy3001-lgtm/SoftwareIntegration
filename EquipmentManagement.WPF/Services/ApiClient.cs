using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace EquipmentManagement.WPF.Services
{
    public static class ApiClient
    {
        public static readonly HttpClient Client = new HttpClient
        {
            BaseAddress = new Uri("https://localhost:7010"),
            Timeout = TimeSpan.FromSeconds(15)
        };

        public static async Task<T> GetAsync<T>(string url)
        {
            var response = await Client.GetAsync(url);
            await EnsureSuccessAsync(response);
            var data = await response.Content.ReadFromJsonAsync<T>();
            return data!;
        }

        public static async Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest payload)
        {
            var response = await Client.PostAsJsonAsync(url, payload);
            await EnsureSuccessAsync(response);
            if (response.Content.Headers.ContentLength == 0)
                return default;
            var raw = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(raw))
                return default;
            return JsonSerializer.Deserialize<TResponse>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }

        public static async Task PutAsync<TRequest>(string url, TRequest payload)
        {
            var response = await Client.PutAsJsonAsync(url, payload);
            await EnsureSuccessAsync(response);
        }

        public static async Task DeleteIdsAsync(string url, List<int> ids)
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, url)
            {
                Content = JsonContent.Create(ids)
            };
            var response = await Client.SendAsync(request);
            await EnsureSuccessAsync(response);
        }

        private static async Task EnsureSuccessAsync(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
                return;

            var body = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("errors", out var errors) &&
                        errors.ValueKind == JsonValueKind.Object)
                    {
                        var messages = new List<string>();
                        foreach (var prop in errors.EnumerateObject())
                        {
                            if (prop.Value.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var item in prop.Value.EnumerateArray())
                                {
                                    messages.Add(item.GetString() ?? prop.Name);
                                }
                            }
                        }
                        if (messages.Count > 0)
                            throw new HttpRequestException(string.Join("\n", messages));
                    }
                    if (doc.RootElement.TryGetProperty("title", out var title))
                    {
                        throw new HttpRequestException(title.GetString() ?? body);
                    }
                }
                catch (JsonException)
                {
                    // Plain text error message from controller
                }
                throw new HttpRequestException(body.Trim('"'));
            }

            throw new HttpRequestException($"Request failed with status code {(int)response.StatusCode} ({response.ReasonPhrase}).");
        }
    }
}

