using System.Text.Json;
using System.Text.Json.Serialization;

namespace Infrastructure.Services.WebServices.OpenFoodFacts
{
    internal static class OFFJson
    {
        /// <summary>OFF sometimes sends numbers as strings (e.g. serving_quantity).</summary>
        public static readonly JsonSerializerOptions Options = new()
        {
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
        };
    }
}
