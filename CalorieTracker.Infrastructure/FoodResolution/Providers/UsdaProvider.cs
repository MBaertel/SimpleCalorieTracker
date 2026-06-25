using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Infrastructure.FoodResolution.Providers;

public class UsdaProvider : IFoodProvider
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private const string BaseUrl = "https://api.nal.usda.gov/fdc/v1";

    public string Name => "USDA";
    public int Priority => 80;

    public UsdaProvider(HttpClient http)
    {
        _http   = http;
        _apiKey = Environment.GetEnvironmentVariable("USDA_API_KEY") ?? string.Empty;
    }

    public async Task<IEnumerable<FoodResolutionResult>> ResolveAsync(FoodQuery query, CancellationToken ct)
    {
        if (query.Barcode is not null) return await ByBarcodeAsync(query.Barcode, ct);
        if (query.Name    is not null) return await ByNameAsync(query, ct);
        return new List<FoodResolutionResult>();
    }

    private async Task<IEnumerable<FoodResolutionResult>> ByBarcodeAsync(string barcode, CancellationToken ct)
    {
        var url  = $"{BaseUrl}/foods/search?api_key={_apiKey}" +
                   $"&query={barcode}&dataType=Branded&pageSize=1";
        var resp = await _http.GetFromJsonAsync<UsdaSearchResponse>(url, ct);
        var food = resp?.Foods?.FirstOrDefault(f => f.GtinUpc == barcode)
                   ?? resp?.Foods?.FirstOrDefault();
        if (food == null) return new List<FoodResolutionResult>();
        var consumable = Map(food, barcode);

        var results = new List<FoodResolutionResult>();
        results.Add(new FoodResolutionResult(consumable, Name, DateTimeOffset.Now));
        return results;
    }

    private async Task<IEnumerable<FoodResolutionResult?>> ByNameAsync(FoodQuery query, CancellationToken ct)
    {
        var url  = $"{BaseUrl}/foods/search?api_key={_apiKey}" +
                   $"&query={Uri.EscapeDataString(query.Name)}&pageSize={query.maxCount}";
        var resp = await _http.GetFromJsonAsync<UsdaSearchResponse>(url, ct);
        var foods = resp?.Foods;
        if (foods == null || !foods.Any()) return new List<FoodResolutionResult>();
        var consumables = foods.Select(food => Map(food, null));

        var results = consumables.Select(c => new FoodResolutionResult(c,Name, DateTimeOffset.Now));
        return results;
    }

    private static Consumable Map(UsdaFood food, string? barcode)
    {
        double Get(string nutrientName) =>
            food.FoodNutrients?.FirstOrDefault(n => n.NutrientName == nutrientName)?.Value ?? 0;

        var nutrition = new Nutrition(
            calories: (decimal)Get("Energy"),
            protein: (decimal)Get("Protein"),
            carbs: (decimal)Get("Carbohydrate, by difference"),
            fat: (decimal)Get("Total lipid (fat)"),
            sugar: (decimal)Get("Sugars, total including NLEA"),
            salt: 0,
            fiber: (decimal)Get("Fiber, total dietary"));

        return new Food(
            Guid.NewGuid(),
            food.Description,
            null,
            nutrition,
            barcode
        )
        {
            Source = "USDA"
        };
    }

    private record UsdaSearchResponse(
        [property: JsonPropertyName("foods")] IReadOnlyList<UsdaFood>? Foods
    );

    private record UsdaFood(
        [property: JsonPropertyName("fdcId")]          int                       FdcId,
        [property: JsonPropertyName("description")]    string                    Description,
        [property: JsonPropertyName("brandOwner")]     string?                   BrandOwner,
        [property: JsonPropertyName("gtinUpc")]        string?                   GtinUpc,
        [property: JsonPropertyName("foodNutrients")]  IReadOnlyList<UsdaNutrient>? FoodNutrients
    );

    private record UsdaNutrient(
        [property: JsonPropertyName("nutrientName")] string NutrientName,
        [property: JsonPropertyName("value")]        double Value
    );
}