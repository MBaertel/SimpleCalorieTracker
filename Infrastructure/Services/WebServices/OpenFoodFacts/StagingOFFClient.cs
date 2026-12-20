using ApplicationLibrary.Foods;
using Domain.Foods;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Infrastructure.Services.WebServices.OpenFoodFacts
{
    /// <summary>Open Food Facts, staging server (world.openfoodfacts.net, basic auth off:off).</summary>
    public class StagingOFFClient : IOnlineFoodDatabase
    {
        private readonly HttpClient _httpClient;
        private static readonly string _userAgent = "SimpleCalorieTracker/0.0.1-DEV (maximilian.baertel@gmail.com)";
        private static readonly string _baseUrl = "https://world.openfoodfacts.net";
        private static readonly string _productEndpoint = "/api/v2/product";
        private static readonly string _searchEndpoint = "/cgi/search.pl";
        private static readonly string _fields = "code,product_name,generic_name,brands,image_thumb_url,image_small_url,serving_size,serving_quantity,product_quantity,product_quantity_unit,nutriments";

        public StagingOFFClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public string Name => "Open Food Facts";

        public async Task<Food?> GetByBarcode(string barcode, CancellationToken cancellationToken = default)
        {
            var uri = $"{_baseUrl}{_productEndpoint}/{Uri.EscapeDataString(barcode)}?fields={_fields}";
            var response = await SendAsync<OFFResponse>(uri, cancellationToken);
            return response is { Status: 1, Product: { IsUsable: true } product } ? product.ToDomain() : null;
        }

        public async Task<IReadOnlyList<Food>> Search(string query, int maxResults = 20, CancellationToken cancellationToken = default)
        {
            var uri = $"{_baseUrl}{_searchEndpoint}?search_terms={Uri.EscapeDataString(query)}" +
                      $"&search_simple=1&action=process&json=1&page_size={maxResults}&fields={_fields}";
            var response = await SendAsync<OFFSearchResponse>(uri, cancellationToken);
            return response?.Products
                .Where(x => x.IsUsable)
                .Select(x => x.ToDomain())
                .ToList() ?? (IReadOnlyList<Food>)Array.Empty<Food>();
        }

        private async Task<T?> SendAsync<T>(string uri, CancellationToken cancellationToken) where T : class
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Add("User-Agent", _userAgent);
            request.Headers.Authorization = GetAuthenticationHeader();

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<T>(stream, OFFJson.Options, cancellationToken);
        }

        private static AuthenticationHeaderValue GetAuthenticationHeader() =>
            new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes("off:off")));
    }
}
