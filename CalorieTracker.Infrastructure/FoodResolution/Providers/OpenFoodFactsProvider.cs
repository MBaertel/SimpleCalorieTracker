using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Infrastructure.FoodResolution.Providers;

public class OpenFoodFactsProvider : IFoodProvider
{
    private readonly HttpClient _http;

    public string Name => "OpenFoodFacts";

    public OpenFoodFactsProvider(HttpClient http)
    {
        _http = http;
        _http.DefaultRequestHeaders.TryAddWithoutValidation(
            "User-Agent", "CalorieTracker/1.0 (hleonmiguel@gmail.com)");
    }

    public async Task<FoodResolutionResult?> ResolveAsync(FoodQuery query, CancellationToken ct)
    {
        if (query.Barcode is not null) return await ByBarcodeAsync(query.Barcode, ct);
        if (query.Name    is not null) return await ByNameAsync(query.Name, ct);
        return null;
    }

    private async Task<FoodResolutionResult?> ByBarcodeAsync(string barcode, CancellationToken ct)
    {
        var url = $"https://world.openfoodfacts.org/api/v2/product/{barcode}.json" +
                  "?fields=product_name,nutriments,code";

        var response = await _http.GetFromJsonAsync<OffBarcodeResponse>(url, ct);
        if (response?.Status != 1 || response.Product is null) return null;
        return Map(response.Product, barcode);
    }

    private async Task<FoodResolutionResult?> ByNameAsync(string name, CancellationToken ct)
    {
        var url = "https://world.openfoodfacts.org/cgi/search.pl" +
                  $"?search_terms={Uri.EscapeDataString(name)}&json=1&page_size=1" +
                  "&fields=product_name,nutriments,code";

        var response = await _http.GetFromJsonAsync<OffSearchResponse>(url, ct);
        var product  = response?.Products?.FirstOrDefault();
        if (product is null) return null;
        return Map(product, product.Code);
    }

    private static FoodResolutionResult? Map(OffProduct product, string? barcode)
    {
        if (string.IsNullOrWhiteSpace(product.ProductName)) return null;
        var n = product.Nutriments;
        return new FoodResolutionResult(
            Name:           product.ProductName,
            Nutrition:      new Nutrition(
                calories: (decimal)(n?.Kcal    ?? 0),
                protein:  (decimal)(n?.Protein ?? 0),
                carbs:    (decimal)(n?.Carbs   ?? 0),
                fat:      (decimal)(n?.Fat     ?? 0),
                sugar:    (decimal)(n?.Sugar   ?? 0),
                salt:     (decimal)(n?.Salt    ?? 0),
                fiber:    (decimal)(n?.Fiber   ?? 0)),
            Barcode:        barcode,
            SourceProvider: "OpenFoodFacts",
            ResolvedAt:     DateTimeOffset.UtcNow);
    }

    private record OffBarcodeResponse(
        [property: JsonPropertyName("status")]  int          Status,
        [property: JsonPropertyName("product")] OffProduct?  Product
    );

    private record OffSearchResponse(
        [property: JsonPropertyName("products")] IReadOnlyList<OffProduct>? Products
    );

    private record OffProduct(
        [property: JsonPropertyName("product_name")] string?       ProductName,
        [property: JsonPropertyName("code")]         string?       Code,
        [property: JsonPropertyName("nutriments")]   OffNutriments? Nutriments
    );

    private record OffNutriments(
        [property: JsonPropertyName("energy-kcal_100g")]    double? Kcal,
        [property: JsonPropertyName("proteins_100g")]        double? Protein,
        [property: JsonPropertyName("carbohydrates_100g")]   double? Carbs,
        [property: JsonPropertyName("fat_100g")]             double? Fat,
        [property: JsonPropertyName("sugars_100g")]          double? Sugar,
        [property: JsonPropertyName("salt_100g")]            double? Salt,
        [property: JsonPropertyName("fiber_100g")]           double? Fiber
    );
}