using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Infrastructure.Services.WebServices.OpenFoodFacts
{
    internal class OFFResponse
    {
        [JsonPropertyName("code")]
        public string ProductCode { get; set; }

        [JsonPropertyName("status")]
        public int Status { get; set; }

        [JsonPropertyName("product")]
        public OFFProduct Product { get; set; }
    }
}
