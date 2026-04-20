using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tests.Data;

namespace Tests.Domain
{
    [TestClass]
    public class NutritionTests
    {
        [TestMethod]
        public void Nutrition_100g()
        {
            var food = ConsumableData.CreateFood();

            Assert.AreEqual(food.NutritionPer100g.Calories, food.GetNutrition(100).Calories, 0.001m);
        }

        [TestMethod]
        public void Nutrition_meal_100g()
        {
            var meal = ConsumableData.CreateMeal();
            var nut1 = meal.Ingredients[0].Consumable.GetNutrition(100);
            var nut2 = meal.GetNutrition(100);

            Assert.AreEqual(nut1.Calories, nut2.Calories, 0.001m);
        }
    }
}
