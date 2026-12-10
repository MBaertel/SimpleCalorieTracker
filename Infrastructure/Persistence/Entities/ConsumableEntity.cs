using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;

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
            new Food(Id, Name, Description, ImageUri, Nutrition?.ToDomain() ?? new(), Barcode, Serving);

        private async Task<Meal> ToMeal(IConsumableRepository repository)
        {
            var ingredients = new List<Ingredient>();
            foreach (var ingredient in IngredientEntities)
            {
                // An ingredient whose consumable was removed can't contribute anything; skip it instead of failing.
                if (await ingredient.ToDomain(repository) is { } domain)
                    ingredients.Add(domain);
            }
            return new Meal(Id, Name, Description, ImageUri, ingredients, CookedWeightGrams, Portions);
        }
    }
}
