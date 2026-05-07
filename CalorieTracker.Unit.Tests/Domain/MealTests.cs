using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Types;
using NUnit.Framework;

namespace CalorieTracker.Unit.Tests.Domain;

[TestFixture]
public class MealTests
{
    // FoodA: 200g ingredient, 100 kcal/100g  → contributes 200 kcal to the full meal
    // FoodB: 100g ingredient, 100 kcal/100g  → contributes 100 kcal to the full meal
    // Total meal weight: 300g, total kcal: 300
    private static readonly Nutrition NutritionPer100G = new(100m, 10m, 20m, 5m, 0m, 0m, 0m);
    private static readonly Food FoodA = new(Guid.NewGuid(), "A", null, "", NutritionPer100G);
    private static readonly Food FoodB = new(Guid.NewGuid(), "B", null, "", NutritionPer100G);

    private Meal BuildMeal() => new(
        Guid.NewGuid(), "Meal", null, "",
        [new Ingredient(FoodA, 200m), new Ingredient(FoodB, 100m)]);

    [Test]
    public void GetNutrition_FullMealWeight_ReturnsTotalIngredientNutrition()
    {
        var meal   = BuildMeal();
        var result = meal.GetNutrition(300m);

        Assert.That(result.Calories, Is.EqualTo(300m));
    }

    [Test]
    public void GetNutrition_HalfMealWeight_ReturnsHalfTotalNutrition()
    {
        var meal   = BuildMeal();
        var result = meal.GetNutrition(150m);

        Assert.That(result.Calories, Is.EqualTo(150m));
    }

    [Test]
    public void GetNutrition_ScalesProportionallyToTotalIngredientWeight()
    {
        var meal    = BuildMeal();
        var full    = meal.GetNutrition(300m);
        var partial = meal.GetNutrition(100m);

        Assert.That(partial.Calories, Is.EqualTo(full.Calories / 3m).Within(0.001m));
    }

    [Test]
    public void GetNutrition_WhenNoIngredients_ReturnsZero()
    {
        var meal   = new Meal(Guid.NewGuid(), "Empty", null, "");
        var result = meal.GetNutrition(100m);

        Assert.That(result.Calories, Is.EqualTo(0m));
    }
}