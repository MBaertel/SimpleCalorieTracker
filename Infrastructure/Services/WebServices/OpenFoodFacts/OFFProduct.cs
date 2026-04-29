using Domain.Foods;
using Domain.Types;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Infrastructure.Services.WebServices.OpenFoodFacts
{
    internal class OFFProduct
    {
        [JsonPropertyName("code")]
        public string Code { get; set; }

        [JsonPropertyName("product_name")]
        public string Name { get; set; }

        [JsonPropertyName("generic_name")]
        public string GenericName { get; set; }

        [JsonPropertyName("product_quantity")]
        public double Quantity { get; set; }

        [JsonPropertyName("product_quantity_unit")]
        public string QuantityUnit { get; set; }

        [JsonPropertyName("image_thumb_url")]
        public string ImageUrl { get; set; }

        [JsonPropertyName("nutriments")]
        public OFFNutrients Nutrients { get; set; }

        [JsonPropertyName("nutriments_estimated")]
        public OFFNutrients NutrientsEstimate { get; set; }


        public Food ToDomain()
        {
            var nutrients = GetNutrition();

            return new Food(Guid.NewGuid(),
                Name,
                GenericName,
                ImageUrl,
                nutrients,
                Code);
        }

        private Nutrition GetNutrition()
        {
            var calories = Nutrients?.Calories != 0 ?
                Nutrients.Calories : NutrientsEstimate.Calories;
            var protein = Nutrients?.Protein != 0 ?
                Nutrients.Protein : NutrientsEstimate.Protein;
            var carbs = Nutrients?.Carbs != 0 ?
                Nutrients.Carbs : NutrientsEstimate.Carbs;
            var fat = Nutrients?.Fat != 0 ?
                Nutrients.Fat : NutrientsEstimate.Fat;
            var sugar = Nutrients?.Sugar != 0 ?
                Nutrients.Sugar : NutrientsEstimate.Sugar;
            var salt = Nutrients?.Salt != 0 ?
                Nutrients.Salt : NutrientsEstimate.Salt;

            return new Nutrition(
                (decimal)calories,
                (decimal)protein,
                (decimal)carbs,
                (decimal)fat,
                (decimal)sugar,
                (decimal)salt,
                0m);
        }
    }
}
