using Domain.Foods;
using Domain.Types;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Infrastructure.Services.WebServices.OpenFoodFacts
{
    internal class OFFProduct
    {
        private static readonly IReadOnlyDictionary<string, Micronutrient> MicronutrientKeys = new Dictionary<string, Micronutrient>
        {
            ["vitamin-a"] = Micronutrient.VitaminA,
            ["vitamin-c"] = Micronutrient.VitaminC,
            ["vitamin-d"] = Micronutrient.VitaminD,
            ["vitamin-e"] = Micronutrient.VitaminE,
            ["vitamin-k"] = Micronutrient.VitaminK,
            ["vitamin-b1"] = Micronutrient.Thiamin,
            ["vitamin-b2"] = Micronutrient.Riboflavin,
            ["vitamin-pp"] = Micronutrient.Niacin,
            ["vitamin-b6"] = Micronutrient.VitaminB6,
            ["vitamin-b9"] = Micronutrient.Folate,
            ["vitamin-b12"] = Micronutrient.VitaminB12,
            ["calcium"] = Micronutrient.Calcium,
            ["iron"] = Micronutrient.Iron,
            ["magnesium"] = Micronutrient.Magnesium,
            ["zinc"] = Micronutrient.Zinc,
            ["potassium"] = Micronutrient.Potassium,
            ["sodium"] = Micronutrient.Sodium,
            ["phosphorus"] = Micronutrient.Phosphorus,
            ["selenium"] = Micronutrient.Selenium,
            ["iodine"] = Micronutrient.Iodine,
            ["copper"] = Micronutrient.Copper,
        };

        private const decimal KilojoulesPerKilocalorie = 4.184m;

        [JsonPropertyName("code")]
        public string? Code { get; set; }

        [JsonPropertyName("product_name")]
        public string? Name { get; set; }

        [JsonPropertyName("generic_name")]
        public string? GenericName { get; set; }

        [JsonPropertyName("brands")]
        public string? Brands { get; set; }

        [JsonPropertyName("image_thumb_url")]
        public string? ImageUrl { get; set; }

        /// <summary>A larger picture (200 px) than the thumbnail (100 px), for the confirmation popup.</summary>
        [JsonPropertyName("image_small_url")]
        public string? SmallImageUrl { get; set; }

        [JsonPropertyName("serving_size")]
        public string? ServingSize { get; set; }

        [JsonPropertyName("serving_quantity")]
        public decimal? ServingQuantity { get; set; }

        /// <summary>Net quantity of the package as a number, e.g. 500 (unit in <see cref="PackageUnit"/>). OFF sends a number or a string.</summary>
        [JsonPropertyName("product_quantity")]
        public JsonElement? PackageQuantity { get; set; }

        [JsonPropertyName("product_quantity_unit")]
        public string? PackageUnit { get; set; }

        /// <summary>Raw nutriments object; values per 100 g are under "{name}_100g", in grams (energy in kcal/kJ).</summary>
        [JsonPropertyName("nutriments")]
        public Dictionary<string, JsonElement>? Nutrients { get; set; }

        [JsonPropertyName("nutriments_estimated")]
        public Dictionary<string, JsonElement>? NutrientsEstimate { get; set; }

        /// <summary>Products without a name or energy value are useless for tracking.</summary>
        public bool IsUsable => !string.IsNullOrWhiteSpace(Name) && Calories() != null;

        public Food ToDomain()
        {
            var description = string.IsNullOrWhiteSpace(GenericName) || GenericName == Name
                ? Brands
                : GenericName;

            return new Food(
                Guid.NewGuid(),
                string.IsNullOrWhiteSpace(Name) ? Code ?? "Unnamed product" : Name.Trim(),
                string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                SmallImageUrl ?? ImageUrl ?? string.Empty,
                GetNutrition(),
                Code,
                ServingQuantity is > 0 ? new Serving(string.IsNullOrWhiteSpace(ServingSize) ? "serving" : ServingSize.Trim(), ServingQuantity.Value) : null,
                FoodKind.Packaged)
            {
                PackageGrams = PackageGrams(),
            };
        }

        /// <summary>
        /// The package's net weight. Drinks are given in ml; OFF records their nutrition per 100 ml as per 100 g too,
        /// so a millilitre counts as a gram here.
        /// </summary>
        private decimal? PackageGrams()
        {
            var quantity = PackageQuantity is { } element ? ReadNumber(element) : null;
            if (quantity is not > 0) return null;
            return (PackageUnit ?? "g").Trim().ToLowerInvariant() switch
            {
                "g" or "ml" or "" => quantity,
                "kg" or "l" => quantity * 1000,
                "cl" => quantity * 10,
                _ => null,
            };
        }

        private Nutrition GetNutrition()
        {
            var micronutrients = MicronutrientAmounts.From(MicronutrientKeys
                // Measured values only: OFF's estimates for micronutrients are guesses from the ingredient list.
                .Select(x => (x.Value, Grams: Read(Nutrients, x.Key + "_100g")))
                .Where(x => x.Grams != null)
                .Select(x => new KeyValuePair<Micronutrient, decimal>(x.Value, Micronutrients.Get(x.Value).FromGrams(x.Grams!.Value))));

            return new Nutrition(
                Calories() ?? 0,
                Per100g("proteins") ?? 0,
                Per100g("carbohydrates") ?? 0,
                Per100g("fat") ?? 0,
                Per100g("sugars") ?? 0,
                Per100g("salt") ?? 0,
                Per100g("fiber") ?? 0,
                micronutrients);
        }

        private decimal? Calories() =>
            Per100g("energy-kcal") ?? (Per100g("energy") is { } kj ? Math.Round(kj / KilojoulesPerKilocalorie, 1) : null);

        /// <summary>Measured value, falling back to OFF's estimate.</summary>
        private decimal? Per100g(string name) =>
            Read(Nutrients, name + "_100g") ?? Read(NutrientsEstimate, name + "_100g");

        private static decimal? Read(Dictionary<string, JsonElement>? values, string key)
        {
            if (values == null || !values.TryGetValue(key, out var element)) return null;
            return ReadNumber(element);
        }

        private static decimal? ReadNumber(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.Number when element.TryGetDecimal(out var d) && d >= 0 => d,
                JsonValueKind.String when decimal.TryParse(element.GetString(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var s) && s >= 0 => s,
                _ => null
            };
        }
    }
}
