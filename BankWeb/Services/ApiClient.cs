using System.Net.Http;
using System.Net.Http.Json;   // ← required for *AsJsonAsync and GetFromJsonAsync
using System.Threading.Tasks;

namespace BankWeb.Services
{
    public class ApiClient
    {
        private readonly HttpClient _http;
        public ApiClient(HttpClient http) => _http = http;

        public async Task<T?> GetAsync<T>(string path) =>
            await _http.GetFromJsonAsync<T>(path);

        public async Task<HttpResponseMessage> PutAsync<T>(string path, T body) =>
            await _http.PutAsJsonAsync(path, body);

        public async Task<HttpResponseMessage> PostAsync<T>(string path, T body) =>
            await _http.PostAsJsonAsync(path, body);

        public async Task<HttpResponseMessage> DeleteAsync(string path) =>
            await _http.DeleteAsync(path);
    }
}

