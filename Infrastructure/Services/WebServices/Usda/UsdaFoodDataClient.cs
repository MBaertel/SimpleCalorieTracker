using ApplicationLibrary.Foods;
using Domain.Foods;
using Domain.Types;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Infrastructure.Services.WebServices.Usda
{
    /// <summary>
    /// USDA FoodData Central: raw and basic ingredients (the Foundation and SR Legacy data sets), with nutrition per 100 g
    /// and household measures (cups, tablespoons, "1 large"). Search results carry the nutrition; the measures come from
    /// the food's details, fetched when it is saved (<see cref="CompleteAsync"/>).
    /// </summary>
    public class UsdaFoodDataClient : IOnlineFoodDatabase
    {
        public const string DemoKey = "DEMO_KEY";
        public const string SourcePrefix = "usda:";
        private const string BaseUrl = "https://api.nal.usda.gov/fdc/v1";
        private const string DataTypes = "Foundation,SR Legacy";
        private const decimal KilojoulesPerKilocalorie = 4.184m;

        internal static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
        };

        /// <summary>Nutrient numbers (FDC "nutrientNumber") of the micronutrients the app tracks.</summary>
        private static readonly IReadOnlyDictionary<string, Micronutrient> MicronutrientNumbers = new Dictionary<string, Micronutrient>
        {
            ["320"] = Micronutrient.VitaminA,   // RAE, µg
            ["401"] = Micronutrient.VitaminC,
            ["328"] = Micronutrient.VitaminD,   // D2 + D3, µg
            ["323"] = Micronutrient.VitaminE,
            ["430"] = Micronutrient.VitaminK,
            ["404"] = Micronutrient.Thiamin,
            ["405"] = Micronutrient.Riboflavin,
            ["406"] = Micronutrient.Niacin,
            ["415"] = Micronutrient.VitaminB6,
            ["435"] = Micronutrient.Folate,     // DFE, µg
            ["418"] = Micronutrient.VitaminB12,
            ["301"] = Micronutrient.Calcium,
            ["303"] = Micronutrient.Iron,
            ["304"] = Micronutrient.Magnesium,
            ["309"] = Micronutrient.Zinc,
            ["306"] = Micronutrient.Potassium,
            ["307"] = Micronutrient.Sodium,
            ["305"] = Micronutrient.Phosphorus,
            ["317"] = Micronutrient.Selenium,
            ["312"] = Micronutrient.Copper,
        };

        private readonly HttpClient _httpClient;
        private readonly IFoodSourceSettings _settings;

        public UsdaFoodDataClient(HttpClient httpClient, IFoodSourceSettings settings)
        {
            _httpClient = httpClient;
            _settings = settings;
        }

        public string Name => "USDA FoodData Central";

        public FoodKind Kind => FoodKind.Raw;

        private string ApiKey => string.IsNullOrWhiteSpace(_settings.UsdaApiKey) ? DemoKey : _settings.UsdaApiKey.Trim();

        /// <summary>Raw ingredients have no barcodes.</summary>
        public Task<Food?> GetByBarcode(string barcode, CancellationToken cancellationToken = default) => Task.FromResult<Food?>(null);

        public async Task<IReadOnlyList<Food>> Search(string query, int maxResults = 20, CancellationToken cancellationToken = default)
        {
            var uri = $"{BaseUrl}/foods/search?query={Uri.EscapeDataString(query)}&dataType={Uri.EscapeDataString(DataTypes)}" +
                      $"&pageSize={maxResults}&api_key={Uri.EscapeDataString(ApiKey)}";
            var response = await SendAsync<SearchResponse>(uri, cancellationToken);
            return response?.Foods
                .Select(x => x.ToDomain())
                .OfType<Food>()
                .ToList() ?? (IReadOnlyList<Food>)Array.Empty<Food>();
        }

        public async Task<Food> CompleteAsync(Food food, CancellationToken cancellationToken = default)
        {
            if (food.SourceId is not { } sourceId || !sourceId.StartsWith(SourcePrefix)) return food;
            var id = sourceId[SourcePrefix.Length..];

            // Without the measures the food is still usable by weight; don't fail the import over them.
            try
            {
                var details = await SendAsync<FoodDetails>($"{BaseUrl}/food/{Uri.EscapeDataString(id)}?api_key={Uri.EscapeDataString(ApiKey)}", cancellationToken);
                details?.AddMeasuresTo(food);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or FoodSourceRefusedException)
            {
            }
            return food;
        }

        private async Task<T?> SendAsync<T>(string uri, CancellationToken cancellationToken) where T : class
        {
            using var response = await _httpClient.GetAsync(uri, cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests) throw new FoodSourceRefusedException(Name, limitReached: true);
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized) throw new FoodSourceRefusedException(Name, limitReached: false);
            if (!response.IsSuccessStatusCode) return null;

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
        }

        internal sealed class SearchResponse
        {
            public List<SearchFood> Foods { get; set; } = new();
        }

        internal class SearchFood
        {
            public long FdcId { get; set; }
            public string? Description { get; set; }
            /// <summary>A plain string in search results (an object in the details).</summary>
            public string? FoodCategory { get; set; }
            public List<SearchNutrient> FoodNutrients { get; set; } = new();

            /// <summary>Null when the food has no name or energy value.</summary>
            public Food? ToDomain()
            {
                if (string.IsNullOrWhiteSpace(Description)) return null;
                var values = FoodNutrients
                    .Where(x => !string.IsNullOrEmpty(x.NutrientNumber) && x.Value is >= 0)
                    .GroupBy(x => x.NutrientNumber!)
                    .ToDictionary(x => x.Key, x => (Value: x.First().Value!.Value, Unit: x.First().UnitName));
                if (ToNutrition(values) is not { } nutrition) return null;

                return new Food(Guid.NewGuid(), Description.Trim(), string.IsNullOrWhiteSpace(FoodCategory) ? null : FoodCategory.Trim(),
                    string.Empty, nutrition, kind: FoodKind.Raw)
                {
                    SourceId = SourcePrefix + FdcId,
                };
            }
        }

        internal sealed class SearchNutrient
        {
            public string? NutrientNumber { get; set; }
            public string? UnitName { get; set; }
            public decimal? Value { get; set; }
        }

        internal sealed class FoodDetails
        {
            public List<FoodPortion> FoodPortions { get; set; } = new();

            public void AddMeasuresTo(Food food)
            {
                foreach (var portion in FoodPortions.OrderBy(x => x.SequenceNumber ?? int.MaxValue))
                {
                    if (portion.GramWeight is not > 0) continue;
                    var unitName = portion.MeasureUnit?.Name?.Trim();
                    var determined = !string.IsNullOrEmpty(unitName) && unitName != "undetermined";
                    if (string.Equals(unitName, "RACC", StringComparison.OrdinalIgnoreCase)) continue; // a labelling reference amount, not a measure
                    // SR Legacy puts the whole measure in the modifier ("cup", "large", "cup, chopped");
                    // Foundation names the unit and may describe it in the modifier.
                    var unit = determined ? unitName! : portion.Modifier ?? portion.PortionDescription;
                    var description = determined ? portion.Modifier : null;
                    if (string.IsNullOrWhiteSpace(unit)) continue;
                    food.AddHouseholdMeasure(portion.Amount is > 0 ? portion.Amount.Value : 1, unit, portion.GramWeight.Value, description);
                }
            }
        }

        internal sealed class FoodPortion
        {
            public decimal? Amount { get; set; }
            public decimal? GramWeight { get; set; }
            public string? Modifier { get; set; }
            public string? PortionDescription { get; set; }
            public int? SequenceNumber { get; set; }
            public MeasureUnit? MeasureUnit { get; set; }
        }

        internal sealed class MeasureUnit
        {
            public string? Name { get; set; }
        }

        /// <summary>Nutrition per 100 g from nutrient number → (value, unit). Null without an energy value.</summary>
        private static Nutrition? ToNutrition(IReadOnlyDictionary<string, (decimal Value, string? Unit)> values)
        {
            decimal? Get(params string[] numbers) =>
                numbers.Select(n => values.TryGetValue(n, out var v) ? v.Value : (decimal?)null).FirstOrDefault(x => x != null);

            // SR Legacy has 208; Foundation foods often only the Atwater energies (958 specific, 957 general).
            var calories = Get("208", "958", "957") ?? (Get("268") is { } kj ? Math.Round(kj / KilojoulesPerKilocalorie, 1) : null);
            if (calories == null) return null;

            var micronutrients = MicronutrientAmounts.From(MicronutrientNumbers
                .Where(x => values.ContainsKey(x.Key))
                .Select(x => (x.Value, Grams: ToGrams(values[x.Key].Value, values[x.Key].Unit)))
                .Where(x => x.Grams != null)
                .Select(x => new KeyValuePair<Micronutrient, decimal>(x.Value, Micronutrients.Get(x.Value).FromGrams(x.Grams!.Value))));

            var sodiumMg = Get("307");
            return new Nutrition(
                calories.Value,
                Get("203") ?? 0,
                Get("205") ?? 0,
                Get("204") ?? 0,
                Get("269", "269.3") ?? 0,
                // Salt is sodium × 2.5.
                sodiumMg is { } mg ? Math.Round(mg * 2.5m / 1000m, 3) : 0,
                Get("291", "293") ?? 0,
                micronutrients);
        }

        private static decimal? ToGrams(decimal value, string? unit) => (unit ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "g" => value,
            "mg" => value / 1000m,
            "ug" or "\u00b5g" or "\u03bcg" or "mcg" => value / 1_000_000m,
            _ => null,
        };
    }
}
