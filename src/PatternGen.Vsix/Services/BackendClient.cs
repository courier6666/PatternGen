using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using PatternGen.Contracts;

namespace PatternGen.Vsix.Services
{
    internal sealed class BackendClient : IDisposable
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Ignore
        };

        private readonly HttpClient _http;

        public BackendClient(string baseUrl, TimeSpan timeout)
        {
            _http = new HttpClient
            {
                BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
                Timeout = timeout
            };
        }

        public async Task<GenerateResponse> GenerateAsync(GenerateRequest request, CancellationToken cancellationToken)
        {
            var json = JsonConvert.SerializeObject(request, JsonSettings);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _http.PostAsync("api/generate", content, cancellationToken).ConfigureAwait(false);
            var payload = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (string.IsNullOrEmpty(payload))
                throw new InvalidOperationException($"Backend returned {(int)response.StatusCode} with empty body.");

            var parsed = JsonConvert.DeserializeObject<GenerateResponse>(payload, JsonSettings);
            return parsed ?? throw new InvalidOperationException("Backend response could not be parsed.");
        }

        public void Dispose() => _http.Dispose();
    }
}
