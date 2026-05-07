using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Infrastructure.FoodResolution.Providers;

public class EanSearchProvider : IFoodProvider
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private const string BaseUrl = "https://api.ean-search.org/api";

    public string Name => "EAN-Search";

    public EanSearchProvider(HttpClient http)
    {
        _http   = http;
        _apiKey = Environment.GetEnvironmentVariable("EANSEARCH_API_KEY") ?? string.Empty;
    }

    // EAN-Search only supports barcode lookup; name search is not offered.
    public async Task<FoodResolutionResult?> ResolveAsync(FoodQuery query, CancellationToken ct)
    {
        if (query.Barcode is null) return null;

        if (string.IsNullOrEmpty(_apiKey)) return null;

        var url  = $"{BaseUrl}?token={_apiKey}&ean={query.Barcode}&format=json";
        var resp = await _http.GetFromJsonAsync<IReadOnlyList<EanProduct>>(url, ct);
        var product = resp?.FirstOrDefault();
        if (product is null || string.IsNullOrWhiteSpace(product.Name)) return null;

        // EAN-Search provides product name only — no nutrition data.
        // Return a zero-nutrition result so the caller knows the product exists;
        // the UI prompts the user to fill in values manually.
        return new FoodResolutionResult(
            Name:           product.Name,
            Nutrition:      new Nutrition(0, 0, 0, 0, 0, 0, 0),
            Barcode:        query.Barcode,
            SourceProvider: "EAN-Search",
            ResolvedAt:     DateTimeOffset.UtcNow);
    }

    private record EanProduct(
        [property: JsonPropertyName("ean")]  string? Ean,
        [property: JsonPropertyName("name")] string? Name
    );
}