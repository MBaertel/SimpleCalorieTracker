using Domain.Types;

namespace Domain.Foods
{
    /// <summary>A typical amount of a food, e.g. "slice" = 45 g.</summary>
    public sealed record Serving(string Label, decimal Grams)
    {
        public decimal Grams { get; } = Grams > 0 ? Grams : throw new ArgumentOutOfRangeException(nameof(Grams), "A serving must weigh more than 0 g.");
    }

    public class Food : Consumable
    {
        public Nutrition NutritionPer100g { get; set; }
        public string? Barcode { get; set; }
        public Serving? Serving { get; set; }

        public Food(Guid id, string name, string? description, string imageUri, Nutrition nutritionPer100g, string? barcode = null, Serving? serving = null)
            : base(id, name, description, imageUri)
        {
            NutritionPer100g = nutritionPer100g;
            Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
            Serving = serving;
        }

        public override Nutrition GetNutrition(decimal grams) => NutritionPer100g * (grams / 100m);

        public override decimal? DefaultAmountGrams => Serving?.Grams;
    }
}
