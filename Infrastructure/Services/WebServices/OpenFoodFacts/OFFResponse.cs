using System.Text.Json.Serialization;

namespace Infrastructure.Services.WebServices.OpenFoodFacts
{
    internal class OFFResponse
    {
        [JsonPropertyName("code")]
        public string? ProductCode { get; set; }

        /// <summary>1 = found, 0 = not found.</summary>
        [JsonPropertyName("status")]
        public int Status { get; set; }

        [JsonPropertyName("product")]
        public OFFProduct? Product { get; set; }
    }

    internal class OFFSearchResponse
    {
        [JsonPropertyName("products")]
        public List<OFFProduct> Products { get; set; } = new();
    }
}
