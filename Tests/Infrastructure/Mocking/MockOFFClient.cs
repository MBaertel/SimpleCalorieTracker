using Domain.Foods;
using Infrastructure.Services.WebServices.OpenFoodFacts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Tests.Infrastructure.Mocking
{
    public class MockOFFClient : IOpenFoodFactsClient
    {
        private Dictionary<string, string> _productJsonExamples;

        public MockOFFClient()
        {
            _productJsonExamples = new();
            _productJsonExamples["3274080005003"] = File.ReadAllText("C:/Users/mbaertel/source/repos/SimpleCalorieTracker/Tests/Infrastructure/Mocking/OFFMockJson.json");
        }

        public async Task<Food?> GetFoodByBarcode(string barcode)
        {
            var json = _productJsonExamples[barcode];

            var obj = JsonSerializer.Deserialize<OFFResponse>(json);
            return obj.Product.ToDomain();
        }
    }
}
