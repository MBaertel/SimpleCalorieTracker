using Domain.Foods;
using Domain.Types;
using System.Globalization;
using System.Text.Json;

namespace Infrastructure.Persistence.Entities
{
    /// <summary>
    /// An online result kept on the device (see <see cref="ApplicationLibrary.Foods.IOnlineFoodCache"/>). The food itself is
    /// stored as JSON: it is only ever read whole, and is not one of the user's foods (nothing refers to it).
    /// </summary>
    internal class CachedOnlineFoodEntity
    {
        /// <summary>"barcode:…" or "source:…", so the same product is kept once.</summary>
        public string Key { get; set; } = string.Empty;
        public FoodKind FoodKind { get; set; }
        public string? Barcode { get; set; }
        /// <summary>Name and description in lower case, for case-insensitive search beyond ASCII ("müsli").</summary>
        public string SearchText { get; set; } = string.Empty;
        public string FoodJson { get; set; } = string.Empty;
        /// <summary>Higher is more recent; the lowest make room when the cache is full.</summary>
        public long LastSeen { get; set; }

        public static string? KeyFor(Food food) =>
            food.Barcode is { Length: > 0 } barcode ? $"barcode:{barcode}"
            : food.SourceId is { Length: > 0 } source ? $"source:{source}"
            : null;

        public static string SearchTextFor(Food food) =>
            $"{food.Name} {food.Description}".Trim().ToLowerInvariant();

        public void CopyFrom(Food food)
        {
            FoodKind = food.Kind;
            Barcode = food.Barcode;
            SearchText = SearchTextFor(food);
            FoodJson = JsonSerializer.Serialize(FoodJsonModel.From(food));
        }

        /// <summary>Null when the stored JSON can't be read (e.g. written by a newer version).</summary>
        public Food? ToDomain()
        {
            try
            {
                return JsonSerializer.Deserialize<FoodJsonModel>(FoodJson)?.ToDomain();
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException or FormatException)
            {
                return null;
            }
        }

        private sealed record PortionJson(string Label, decimal Grams);

        private sealed class FoodJsonModel
        {
            public Guid Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? Description { get; set; }
            public string? ImageUri { get; set; }
            public string? Barcode { get; set; }
            public string? SourceId { get; set; }
            public FoodKind Kind { get; set; }
            public decimal Calories { get; set; }
            public decimal Protein { get; set; }
            public decimal Carbs { get; set; }
            public decimal Fat { get; set; }
            public decimal Sugar { get; set; }
            public decimal Salt { get; set; }
            public decimal Fiber { get; set; }
            public Dictionary<string, string>? Micronutrients { get; set; }
            public string? ServingLabel { get; set; }
            public decimal? ServingGrams { get; set; }
            public decimal? PackageGrams { get; set; }
            public decimal? DensityGramsPerMl { get; set; }
            public List<PortionJson>? Portions { get; set; }

            public static FoodJsonModel From(Food food)
            {
                var n = food.NutritionPer100g;
                return new FoodJsonModel
                {
                    Id = food.Id,
                    Name = food.Name,
                    Description = food.Description,
                    ImageUri = food.ImageUri,
                    Barcode = food.Barcode,
                    SourceId = food.SourceId,
                    Kind = food.Kind,
                    Calories = n.Calories,
                    Protein = n.Protein,
                    Carbs = n.Carbs,
                    Fat = n.Fat,
                    Sugar = n.Sugar,
                    Salt = n.Salt,
                    Fiber = n.Fiber,
                    Micronutrients = n.Micronutrients.IsEmpty
                        ? null
                        : n.Micronutrients.Values.ToDictionary(x => x.Key.ToString(), x => x.Value.ToString(CultureInfo.InvariantCulture)),
                    ServingLabel = food.Serving?.Label,
                    ServingGrams = food.Serving?.Grams,
                    PackageGrams = food.PackageGrams,
                    DensityGramsPerMl = food.DensityGramsPerMl,
                    Portions = food.Portions.Count == 0 ? null : food.Portions.Select(x => new PortionJson(x.Label, x.Grams)).ToList(),
                };
            }

            public Food ToDomain()
            {
                var micronutrients = MicronutrientAmounts.From((Micronutrients ?? new())
                    // Unknown names (e.g. from a newer app version) are skipped.
                    .Where(x => Enum.TryParse<Micronutrient>(x.Key, out _))
                    .Select(x => new KeyValuePair<Micronutrient, decimal>(
                        Enum.Parse<Micronutrient>(x.Key), decimal.Parse(x.Value, CultureInfo.InvariantCulture))));
                var nutrition = new Nutrition(Calories, Protein, Carbs, Fat, Sugar, Salt, Fiber, micronutrients);
                var serving = ServingGrams is > 0 ? new Serving(string.IsNullOrWhiteSpace(ServingLabel) ? "serving" : ServingLabel, ServingGrams.Value) : null;

                return new Food(Id == Guid.Empty ? Guid.NewGuid() : Id, Name, Description, ImageUri ?? string.Empty, nutrition, Barcode, serving, Kind)
                {
                    PackageGrams = PackageGrams is > 0 ? PackageGrams : null,
                    DensityGramsPerMl = DensityGramsPerMl is > 0 ? DensityGramsPerMl : null,
                    Portions = (Portions ?? new()).Where(x => !string.IsNullOrWhiteSpace(x.Label) && x.Grams > 0)
                        .Select(x => new Serving(x.Label, x.Grams)).ToList(),
                    SourceId = SourceId,
                };
            }
        }
    }
}
