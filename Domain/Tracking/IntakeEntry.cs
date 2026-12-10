using Domain.Types;

namespace Domain.Tracking
{
    /// <summary>
    /// Something eaten. Nutrition is a snapshot taken when logging, so editing or deleting
    /// the food later doesn't rewrite history. Quick-kcal entries only have calories.
    /// </summary>
    public class IntakeEntry : TimeSeriesEntry
    {
        public Guid? ConsumableId { get; set; }
        public decimal? AmountGrams { get; set; }
        public decimal? CaloriesConsumed { get; set; }

        // Macros in grams; null for quick-kcal entries.
        public decimal? Protein { get; set; }
        public decimal? Carbs { get; set; }
        public decimal? Fat { get; set; }
        public decimal? Sugar { get; set; }
        public decimal? Salt { get; set; }
        public decimal? Fiber { get; set; }

        public MicronutrientAmounts Micronutrients { get; set; } = MicronutrientAmounts.Empty;

        public bool HasMacros => Protein != null;

        public void SetNutrition(Nutrition nutrition)
        {
            CaloriesConsumed = nutrition.Calories;
            Protein = nutrition.Protein;
            Carbs = nutrition.Carbs;
            Fat = nutrition.Fat;
            Sugar = nutrition.Sugar;
            Salt = nutrition.Salt;
            Fiber = nutrition.Fiber;
            Micronutrients = nutrition.Micronutrients;
        }

        public Nutrition GetNutrition() => new(
            CaloriesConsumed ?? 0, Protein ?? 0, Carbs ?? 0, Fat ?? 0, Sugar ?? 0, Salt ?? 0, Fiber ?? 0, Micronutrients);
    }
}
