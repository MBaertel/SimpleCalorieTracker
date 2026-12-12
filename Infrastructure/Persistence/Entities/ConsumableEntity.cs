using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using System.Text.Json;

namespace Infrastructure.Persistence.Entities
{
    internal class ConsumableEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string ImageUri { get; set; } = string.Empty;
        public ConsumableType ConsumableType { get; set; }

        // Foods
        public NutritionEntity? Nutrition { get; set; }
        public string? Barcode { get; set; }
        public string? ServingLabel { get; set; }
        public decimal? ServingGrams { get; set; }
        public FoodKind FoodKind { get; set; }
        public decimal? PackageGrams { get; set; }
        public decimal? DensityGramsPerMl { get; set; }
        /// <summary>Household measures as JSON: [{"Label":"large","Grams":50}].</summary>
        public string? PortionsJson { get; set; }
        public string? SourceId { get; set; }
        public bool IsCatalog { get; set; }

        // Meals
        public List<IngredientEntity> IngredientEntities { get; set; } = new();
        public decimal? CookedWeightGrams { get; set; }
        public int? Portions { get; set; }

        public Serving? Serving =>
            ServingGrams is { } grams && grams > 0 ? new Serving(ServingLabel ?? "serving", grams) : null;

        public async Task<Consumable> ToDomain(IConsumableRepository repository)
        {
            return ConsumableType switch
            {
                ConsumableType.Food => ToFood(),
                ConsumableType.Meal => await ToMeal(repository),
                _ => throw new InvalidOperationException($"Consumable {Id} has no known type.")
            };
        }

        private Food ToFood() =>
            new Food(Id, Name, Description, ImageUri, Nutrition?.ToDomain() ?? new(), Barcode, Serving, FoodKind)
            {
                PackageGrams = PackageGrams is > 0 ? PackageGrams : null,
                DensityGramsPerMl = DensityGramsPerMl is > 0 ? DensityGramsPerMl : null,
                Portions = ReadPortions(PortionsJson),
                SourceId = SourceId,
                IsCatalog = IsCatalog,
            };

        /// <summary>A new row for a food, with its nutrition.</summary>
        public static ConsumableEntity FromFood(Food food)
        {
            var entity = new ConsumableEntity
            {
                Id = food.Id,
                Name = food.Name,
                Description = food.Description,
                ImageUri = food.ImageUri,
                ConsumableType = ConsumableType.Food,
                Nutrition = NutritionEntity.FromDomain(food.Id, food.NutritionPer100g),
            };
            entity.CopyFoodDetails(food);
            return entity;
        }

        public void CopyFoodDetails(Food food)
        {
            Barcode = food.Barcode;
            ServingLabel = food.Serving?.Label;
            ServingGrams = food.Serving?.Grams;
            FoodKind = food.Kind;
            PackageGrams = food.PackageGrams;
            DensityGramsPerMl = food.DensityGramsPerMl;
            PortionsJson = food.Portions.Count == 0 ? null : JsonSerializer.Serialize(food.Portions.Select(x => new PortionJson(x.Label, x.Grams)));
            SourceId = food.SourceId;
            IsCatalog = food.IsCatalog;
        }

        private sealed record PortionJson(string Label, decimal Grams);

        private static List<Serving> ReadPortions(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new();
            try
            {
                return (JsonSerializer.Deserialize<List<PortionJson>>(json) ?? new())
                    .Where(x => !string.IsNullOrWhiteSpace(x.Label) && x.Grams > 0)
                    .Select(x => new Serving(x.Label, x.Grams))
                    .ToList();
            }
            catch (JsonException)
            {
                return new();
            }
        }

        private async Task<Meal> ToMeal(IConsumableRepository repository)
        {
            var ingredients = new List<Ingredient>();
            foreach (var ingredient in IngredientEntities.OrderBy(x => x.Position))
            {
                // An ingredient whose consumable was removed can't contribute anything; skip it instead of failing.
                if (await ingredient.ToDomain(repository) is { } domain)
                    ingredients.Add(domain);
            }
            return new Meal(Id, Name, Description, ImageUri, ingredients, CookedWeightGrams, Portions);
        }
    }
}
