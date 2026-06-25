using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Infrastructure.FoodResolution.Providers;

public class OpenFoodFactsProvider : IFoodProvider
{
    private readonly HttpClient _http;

    public string Name => "OpenFoodFacts";
    public int Priority => 70;

    public OpenFoodFactsProvider(HttpClient http)
    {
        _http = http;
        _http.DefaultRequestHeaders.TryAddWithoutValidation(
            "User-Agent", "CalorieTracker/1.0 (hleonmiguel@gmail.com)");
    }

    public async Task<IEnumerable<FoodResolutionResult>> ResolveAsync(FoodQuery query, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(query.Barcode)) return await ByBarcodeAsync(query.Barcode, ct);
        return new List<FoodResolutionResult>();
    }

    private async Task<IEnumerable<FoodResolutionResult>> ByBarcodeAsync(string barcode, CancellationToken ct)
    {
        var url = $"https://world.openfoodfacts.org/api/v2/product/{barcode}.json" +
                  "?fields=product_name,nutriments,code";

        var response = await _http.GetFromJsonAsync<OffBarcodeResponse>(url, ct);
        if (response?.Status != 1 || response.Product is null) return null;
        var food = Map(response.Product, barcode);
        if (food == null) return new List<FoodResolutionResult>();

        var results = new List<FoodResolutionResult>();
        results.Add(new FoodResolutionResult(food, Name, DateTimeOffset.Now));
        return results;
    }

    private static Consumable? Map(OffProduct product, string barcode)
    {
        if (string.IsNullOrWhiteSpace(product.ProductName)) return null;
        var n = product.Nutriments;
        var nutrition = new Nutrition(
                calories: (decimal)(n?.Kcal ?? 0),
                protein: (decimal)(n?.Protein ?? 0),
                carbs: (decimal)(n?.Carbs ?? 0),
                fat: (decimal)(n?.Fat ?? 0),
                sugar: (decimal)(n?.Sugar ?? 0),
                salt: (decimal)(n?.Salt ?? 0),
                fiber: (decimal)(n?.Fiber ?? 0));

        return new Food(
            Guid.NewGuid(),
            product.ProductName,
            null,
            nutrition,
            barcode)
        { 
            Source = "OpenFoodFacts",
            ImageUri = product.ImageUrl,
        };
    }

    private record OffBarcodeResponse(
        [property: JsonPropertyName("status")]  int          Status,
        [property: JsonPropertyName("product")] OffProduct?  Product
    );

    private record OffProduct(
        [property: JsonPropertyName("product_name")] string?        ProductName,
        [property: JsonPropertyName("code")]         string?        Code,
        [property: JsonPropertyName("image_url")]    string?        ImageUrl,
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