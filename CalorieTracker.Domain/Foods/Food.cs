using CalorieTracker.Domain.Types;

namespace CalorieTracker.Domain.Foods;

public class Food : Consumable
{
    public Nutrition NutritionPer100g { get; set; }
    public string?   Barcode          { get; set; }

    public Food(Guid id, string name, string? description, string imageUri,
                Nutrition nutritionPer100g, string? barcode = null)
        : base(id, name, description, imageUri)
    {
        NutritionPer100g = nutritionPer100g;
        Barcode          = barcode;
    }

    public override Nutrition GetNutrition(decimal grams) =>
        NutritionPer100g * (grams / 100m);
}
