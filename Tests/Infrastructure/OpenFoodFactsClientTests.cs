using Domain.Types;
using Infrastructure.Services.WebServices.OpenFoodFacts;
using System.Net;
using System.Text;

namespace Tests.Infrastructure
{
    [TestClass]
    public class OpenFoodFactsClientTests
    {
        private static string SampleProductJson =>
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Infrastructure", "Mocking", "OFFMockJson.json"));

        private sealed class FakeHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, string?> _respond;
            public List<Uri> Requests { get; } = new();

            public FakeHandler(Func<HttpRequestMessage, string?> respond) => _respond = respond;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request.RequestUri!);
                var body = _respond(request);
                return Task.FromResult(body == null
                    ? new HttpResponseMessage(HttpStatusCode.NotFound)
                    : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
            }
        }

        [TestMethod]
        public async Task GetByBarcode_maps_product()
        {
            var handler = new FakeHandler(_ => SampleProductJson);
            var client = new StagingOFFClient(new HttpClient(handler));

            var product = await client.GetByBarcode("3274080005003");

            Assert.IsNotNull(product);
            Assert.AreEqual("Eau De Source", product.Name);
            Assert.AreEqual("3274080005003", product.Barcode);
            Assert.AreEqual(0.00275m, product.NutritionPer100g.Salt, 0.00001m);
            Assert.AreEqual(1000m, product.Serving!.Grams);
            Assert.AreEqual("1l", product.Serving.Label);
            // Minerals are reported in grams per 100 g and stored in the nutrient's unit (mg).
            Assert.AreEqual(3.8m, product.NutritionPer100g.Micronutrients.Get(Micronutrient.Calcium)!.Value, 0.0001m);
            Assert.AreEqual(1.1m, product.NutritionPer100g.Micronutrients.Get(Micronutrient.Sodium)!.Value, 0.0001m);
            Assert.IsFalse(product.NutritionPer100g.Micronutrients.Has(Micronutrient.Iron));
            StringAssert.Contains(handler.Requests[0].AbsolutePath, "/api/v2/product/3274080005003");
        }

        [TestMethod]
        public async Task GetByBarcode_returns_null_when_not_found()
        {
            var client = new StagingOFFClient(new HttpClient(new FakeHandler(_ => "{\"status\":0}")));
            Assert.IsNull(await client.GetByBarcode("123"));

            var missing = new StagingOFFClient(new HttpClient(new FakeHandler(_ => null)));
            Assert.IsNull(await missing.GetByBarcode("123"));
        }

        [TestMethod]
        public async Task Search_maps_usable_products_and_reads_strings_and_kilojoules()
        {
            const string json = """
            {"count":3,"products":[
              {"code":"1","product_name":"Skyr","serving_quantity":"150","serving_size":"150 g",
               "nutriments":{"energy-kcal_100g":63,"proteins_100g":"11","carbohydrates_100g":4,"fat_100g":0.2,"fiber_100g":0}},
              {"code":"2","product_name":"Rye bread","nutriments":{"energy_100g":954}},
              {"code":"3","product_name":"","nutriments":{"energy-kcal_100g":10}},
              {"code":"4","product_name":"No energy","nutriments":{}}
            ]}
            """;
            var handler = new FakeHandler(_ => json);
            var client = new StagingOFFClient(new HttpClient(handler));

            var results = await client.Search("sky r", 20);

            Assert.AreEqual(2, results.Count);
            Assert.AreEqual("Skyr", results[0].Name);
            Assert.AreEqual(11m, results[0].NutritionPer100g.Protein);
            Assert.AreEqual(4m, results[0].NutritionPer100g.Carbs);
            Assert.AreEqual(150m, results[0].Serving!.Grams);
            Assert.AreEqual(228m, Math.Round(results[1].NutritionPer100g.Calories));
            StringAssert.Contains(handler.Requests[0].Query, "search_terms=sky%20r");
        }
    }
}
