using Domain.Foods;
using Domain.Types;

namespace ApplicationLibrary.Persistence.Consumables
{
    public enum ConsumableKind
    {
        Food,
        Meal
    }

    /// <summary>
    /// Read model for lists and search results.
    /// </summary>
    /// <param name="NutritionPer100g">
    /// Set for foods. Null for meals, whose nutrition is derived from their ingredients;
    /// load the meal through <see cref="IConsumableRepository"/> to compute it.
    /// </param>
    public record ConsumableSummary(
        Guid Id,
        string Name,
        string? Description,
        string ImageUri,
        ConsumableKind Kind,
        string? Barcode,
        Nutrition? NutritionPer100g,
        Serving? Serving = null,
        FoodKind FoodKind = FoodKind.Packaged,
        decimal? PackageGrams = null,
        bool IsCatalog = false);
}
