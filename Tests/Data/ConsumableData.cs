using Domain.Foods;
using Domain.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests.Data
{
    internal static class ConsumableData
    {
        public static Food CreateFood(string name = "Apple") =>
            new Food(Guid.NewGuid(), name, "", "", new Nutrition(100, 0, 0, 0, 0, 0, 0));

        public static Meal CreateMeal(string name = "Breakfast") =>
            new Meal(Guid.NewGuid(), name, "", "", new List<Ingredient>() { new Ingredient(CreateFood(),100) });
    }
}
