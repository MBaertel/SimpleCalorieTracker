using Domain.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Foods
{
    public class Meal : Consumable
    {
        public List<Ingredient> Ingredients { get; private set; }

        public Meal(Guid id,string name,string? description,string imageUri,IEnumerable<Ingredient> ingredients = null)
            :base(id,name,description,imageUri)
        {
            Ingredients = ingredients.ToList() ?? new();
        }

        public override Nutrition GetNutrition(decimal grams)
        {
            if (!Ingredients.Any()) return new Nutrition();

            var factor = grams / 100m;
            Nutrition total = new Nutrition();

            foreach (var ingredient in Ingredients)
            {
                var ingredientNutrition = ingredient.Consumable.GetNutrition(ingredient.Grams * factor);
                total += ingredientNutrition;
            }

            return total;
        }
    }
}
