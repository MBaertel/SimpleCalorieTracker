using Domain.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Foods
{
    public class Food : Consumable
    {
        public Nutrition NutritionPer100g { get; set; }
        public string? Barcode { get; set; }

        public Food(Guid id,string name,string? description,string imageUri, Nutrition nutritionPer100g,string? barcode = null)
            :base(id,name,description,imageUri)
        {
            NutritionPer100g = nutritionPer100g;
            Barcode = barcode ?? null;
        }

        public override Nutrition GetNutrition(decimal grams)
        {
            var factor = grams / 100m;
            return NutritionPer100g * factor;
        }
    }
}
