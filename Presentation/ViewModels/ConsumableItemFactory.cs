using Presentation.Utils;
using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using Domain.Types;
using System.Globalization;

namespace Presentation.ViewModels
{
    internal static class ConsumableItemFactory
    {
        public static ConsumableItem FromSummary(ConsumableSummary summary, bool showDivider)
        {
            var isMeal = summary.Kind == ConsumableKind.Meal;
            var origin = isMeal ? "Meal"
                : summary.IsCatalog ? "Built-in · USDA"
                : summary.FoodKind == FoodKind.Raw ? "Raw ingredient"
                : summary.Barcode != null ? "Scanned" : "Created by you";
            var details = new[]
            {
                origin,
                summary.Serving is { } serving ? ServingText(serving) : null,
                summary.PackageGrams is { } package ? $"package {Format.Smart(package)} g" : null,
            }.Where(x => x != null);
            var (protein, carbs, fat) = summary.NutritionPer100g is { } n ? EnergyShares(n) : (0, 0, 0);

            return new ConsumableItem(
                summary.Id,
                summary.Name,
                isMeal,
                string.Join(" · ", details),
                summary.NutritionPer100g is { } nutrition ? Format.Number(nutrition.Calories) : Format.Missing,
                "kcal/100 g",
                protein, carbs, fat,
                showDivider,
                isMeal ? null : summary.FoodKind == FoodKind.Raw ? "Raw" : "Food");
        }

        /// <summary>An online result that isn't saved yet; <paramref name="sourceName"/> leads the subtitle when given.</summary>
        public static ConsumableItem FromOnline(Food food, bool showDivider, string? sourceName = null)
        {
            var (protein, carbs, fat) = EnergyShares(food.NutritionPer100g);
            var details = new[]
            {
                sourceName,
                food.Description,
                food.Serving is { } s ? ServingText(s) : null,
                food.PackageGrams is { } package ? $"package {Format.Smart(package)} g" : null,
            }.Where(x => !string.IsNullOrWhiteSpace(x));

            return new ConsumableItem(food.Id, food.Name, false, string.Join(" · ", details),
                Format.Number(food.NutritionPer100g.Calories), "kcal/100 g", protein, carbs, fat, showDivider,
                food.Kind == FoodKind.Raw ? "Raw" : "Food");
        }

        /// <summary>
        /// Portioned meals show calories per portion, others per 100 g of the finished meal (as in the design).
        /// </summary>
        public static ConsumableItem FromMeal(Meal meal, bool showDivider)
        {
            var (protein, carbs, fat) = EnergyShares(meal.TotalNutrition);
            var count = meal.Ingredients.Count;
            var ingredients = count == 1 ? "1 ingredient" : $"{count} ingredients";

            string subtitle, calories, unit;
            if (meal.PortionGrams is { } portion)
            {
                subtitle = $"{Plural(meal.Portions!.Value, "portion")} · {ingredients}";
                calories = Format.Number(meal.GetNutrition(portion).Calories);
                unit = "kcal/portion";
            }
            else
            {
                subtitle = meal.CookedWeightGrams is { } cooked
                    ? $"{Format.Number(cooked)} g cooked · {ingredients}"
                    : $"{Format.Number(meal.TotalWeightGrams)} g · {ingredients}";
                calories = meal.TotalWeightGrams > 0 ? Format.Number(meal.NutritionPer100g.Calories) : Format.Missing;
                unit = "kcal/100 g";
            }

            return new ConsumableItem(meal.Id, meal.Name, true, subtitle, calories, unit, protein, carbs, fat, showDivider);
        }

        /// <summary>"1 portion", "2 slices" when the amount is a whole number of servings, otherwise "150 g".</summary>
        public static string AmountText(Consumable consumable, decimal grams)
        {
            var (unitGrams, label) = consumable switch
            {
                Meal { PortionGrams: { } portion } => (portion, "portion"),
                Food { Serving: { } serving } => (serving.Grams, serving.Label),
                _ => (0m, string.Empty)
            };

            if (unitGrams > 0)
            {
                var count = grams / unitGrams;
                if (Math.Abs(count - Math.Round(count)) < 0.01m && Math.Round(count) >= 1)
                    return Plural((int)Math.Round(count), label);
            }
            return $"{Format.Number(grams)} g";
        }

        private static string ServingText(Serving serving) =>
            $"{serving.Label} {Format.Number(serving.Grams)} g";

        private static string Plural(int count, string label) =>
            count == 1 || label.Contains(' ') || label.Any(char.IsDigit)
                ? $"{count.ToString(CultureInfo.CurrentCulture)} {label}"
                : $"{count.ToString(CultureInfo.CurrentCulture)} {label}s";

        /// <summary>Share of energy from each macro (4/4/9 kcal per gram).</summary>
        private static (double Protein, double Carbs, double Fat) EnergyShares(Nutrition n) =>
            ((double)n.Protein * 4, (double)n.Carbs * 4, (double)n.Fat * 9);
    }
}
