using Domain.Foods;
using Domain.Types;
using Tests.Data;

namespace Tests.Domain
{
    [TestClass]
    public class MealNutritionTests
    {
        // 300 g pasta at 350 kcal/100 g + 400 g sauce at 50 kcal/100 g = 1,250 kcal, 700 g raw.
        private static Meal CreatePastaBake(decimal? cookedWeight = null, int? portions = null) =>
            new(Guid.NewGuid(), "Pasta bake", null, "", new[]
            {
                new Ingredient(ConsumableData.CreateFood("Pasta", 350), 300),
                new Ingredient(ConsumableData.CreateFood("Sauce", 50), 400),
            }, cookedWeight, portions);

        [TestMethod]
        public void Whole_recipe_weighs_the_sum_of_its_ingredients_when_not_weighed()
        {
            var meal = CreatePastaBake();

            Assert.AreEqual(700m, meal.TotalWeightGrams);
            Assert.AreEqual(1250m, meal.TotalNutrition.Calories);
            Assert.AreEqual(1250m, meal.GetNutrition(700).Calories);
        }

        [TestMethod]
        public void Per_100g_is_derived_from_the_full_weight()
        {
            var meal = CreatePastaBake();

            Assert.AreEqual(1250m / 7m, meal.NutritionPer100g.Calories, 0.0001m);
            Assert.AreEqual(1250m / 7m * 2.5m, meal.GetNutrition(250).Calories, 0.0001m);
        }

        [TestMethod]
        public void Cooked_weight_replaces_the_raw_weight()
        {
            // Pasta absorbs water: the finished bake weighs 1,000 g.
            var meal = CreatePastaBake(cookedWeight: 1000);

            Assert.AreEqual(1000m, meal.TotalWeightGrams);
            Assert.AreEqual(125m, meal.NutritionPer100g.Calories, 0.0001m);
            Assert.AreEqual(1250m, meal.GetNutrition(1000).Calories, 0.0001m);
        }

        [TestMethod]
        public void Portions_split_the_full_weight()
        {
            var meal = CreatePastaBake(cookedWeight: 1000, portions: 4);

            Assert.AreEqual(250m, meal.PortionGrams);
            Assert.AreEqual(250m, meal.DefaultAmountGrams);
            Assert.AreEqual(312.5m, meal.GetNutrition(meal.PortionGrams!.Value).Calories, 0.0001m);
        }

        [TestMethod]
        public void Empty_meal_has_no_nutrition()
        {
            var meal = new Meal(Guid.NewGuid(), "Empty", null, "");

            Assert.AreEqual(0m, meal.TotalWeightGrams);
            Assert.AreEqual(0m, meal.GetNutrition(100).Calories);
            Assert.IsNull(meal.DefaultAmountGrams);
        }

        [TestMethod]
        public void Nested_meals_use_their_own_weight()
        {
            var sauce = new Meal(Guid.NewGuid(), "Sauce", null, "",
                new[] { new Ingredient(ConsumableData.CreateFood("Tomato", 20), 500) }, cookedWeightGrams: 250);
            var dish = new Meal(Guid.NewGuid(), "Dish", null, "", new[] { new Ingredient(sauce, 100) });

            // 100 g of a sauce reduced to half its weight carries 40 kcal.
            Assert.AreEqual(40m, dish.TotalNutrition.Calories, 0.0001m);
        }

        [TestMethod]
        public void Invalid_weights_are_rejected()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => CreatePastaBake(cookedWeight: 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => CreatePastaBake(portions: 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Ingredient(ConsumableData.CreateFood(), 0));
        }

        [TestMethod]
        public void Micronutrients_flow_through_meals()
        {
            var spinach = new Food(Guid.NewGuid(), "Spinach", null, "",
                new Nutrition(23, 3, 4, 0, 0, 0, 2, MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.Iron] = 2.7m })));
            var meal = new Meal(Guid.NewGuid(), "Salad", null, "",
                new[] { new Ingredient(spinach, 200), new Ingredient(ConsumableData.CreateFood(), 100) });

            Assert.AreEqual(5.4m, meal.TotalNutrition.Micronutrients.Get(Micronutrient.Iron)!.Value, 0.0001m);
            Assert.AreEqual(1.8m, meal.NutritionPer100g.Micronutrients.Get(Micronutrient.Iron)!.Value, 0.0001m);
        }
    }
}
