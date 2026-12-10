using Domain.Foods;
using Domain.Types;

namespace Tests.Data
{
    internal static class ConsumableData
    {
        public static Food CreateFood(string name = "Apple", decimal kcalPer100g = 100, string? barcode = null) =>
            new Food(Guid.NewGuid(), name, "", "", new Nutrition(kcalPer100g, 0, 0, 0, 0, 0, 0), barcode);

        public static Meal CreateMeal(string name = "Breakfast") =>
            new Meal(Guid.NewGuid(), name, "", "", new List<Ingredient>() { new Ingredient(CreateFood(), 100) });
    }
}
