using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Infrastructure.Services.WebServices.OpenFoodFacts
{
    internal class OFFNutrients
    {
        [JsonPropertyName("alcohol_100g")]
        public double Alcohol { get; set; }

        [JsonPropertyName("cabohydrates_100g")]
        public double Carbs { get; set; }

        [JsonPropertyName("energy-kcal_100g")]
        public double Calories { get; set; }

        [JsonPropertyName("fat_100g")]
        public double Fat {  get; set; }

        [JsonPropertyName("proteins_100g")]
        public double Protein { get; set; }

        [JsonPropertyName("salt_100g")]
        public double Salt { get; set; }

        [JsonPropertyName("sugars_100g")]
        public double Sugar { get; set; }
    }
}
