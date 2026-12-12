using Domain.Types;
using Infrastructure.Services.WebServices.OpenFoodFacts;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Tests.Infrastructure
{
    /// <summary>How unusual or incomplete Open Food Facts data is mapped.</summary>
    [TestClass]
    public class OpenFoodFactsMappingTests
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _body;
            public StubHandler(HttpStatusCode status, string body) { _status = status; _body = body; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") });
        }

        private static StagingOFFClient Client(string body, HttpStatusCode status = HttpStatusCode.OK) =>
            new(new HttpClient(new StubHandler(status, body)));

        private static OFFProduct Product(string json) => JsonSerializer.Deserialize<OFFProduct>(json, OFFJson.Options)!;

        [TestMethod]
        public void Client_is_named()
        {
            Assert.AreEqual("Open Food Facts", Client("{}").Name);
        }

        [TestMethod]
        public async Task Search_returns_nothing_on_a_server_error()
        {
            var results = await Client("oops", HttpStatusCode.InternalServerError).Search("milk");

            Assert.AreEqual(0, results.Count);
        }

        [TestMethod]
        public async Task Barcode_with_unusable_product_returns_null()
        {
            Assert.IsNull(await Client("""{"status":1,"product":{"product_name":"No energy","nutriments":{}}}""").GetByBarcode("1"));
            Assert.IsNull(await Client("""{"status":1}""").GetByBarcode("1"));
        }

        [TestMethod]
        public void The_package_size_is_read_in_grams()
        {
            const string nutriments = "\"nutriments\":{\"energy-kcal_100g\":50}";
            decimal? Package(string fields) => Product($$"""{"product_name":"Kefir",{{fields}}{{nutriments}}}""").ToDomain().PackageGrams;

            Assert.AreEqual(500m, Package("\"product_quantity\":500,\"product_quantity_unit\":\"g\","));
            Assert.AreEqual(330m, Package("\"product_quantity\":\"330\",\"product_quantity_unit\":\"ml\","));
            Assert.AreEqual(1500m, Package("\"product_quantity\":1.5,\"product_quantity_unit\":\"kg\","));
            Assert.AreEqual(250m, Package("\"product_quantity\":25,\"product_quantity_unit\":\"cl\","));
            Assert.AreEqual(400m, Package("\"product_quantity\":400,"));
            Assert.IsNull(Package("\"product_quantity\":6,\"product_quantity_unit\":\"pieces\","));
            Assert.IsNull(Package("\"product_quantity\":0,"));
            Assert.IsNull(Package(""));
            Assert.AreEqual(global::Domain.Foods.FoodKind.Packaged, Product($$"""{"product_name":"Kefir",{{nutriments}}}""").ToDomain().Kind);
        }

        [TestMethod]
        public void Description_prefers_a_distinct_generic_name_then_the_brand()
        {
            const string nutriments = "\"nutriments\":{\"energy-kcal_100g\":50}";

            Assert.AreEqual("Fermented milk", Product($$"""{"product_name":"Kefir","generic_name":" Fermented milk ","brands":"Acme",{{nutriments}}}""").ToDomain().Description);
            Assert.AreEqual("Acme", Product($$"""{"product_name":"Kefir","generic_name":"Kefir","brands":"Acme",{{nutriments}}}""").ToDomain().Description);
            Assert.AreEqual("Acme", Product($$"""{"product_name":"Kefir","generic_name":"  ","brands":" Acme ",{{nutriments}}}""").ToDomain().Description);
            Assert.IsNull(Product($$"""{"product_name":"Kefir","brands":" ",{{nutriments}}}""").ToDomain().Description);
        }

        [TestMethod]
        public void Unnamed_product_is_named_after_its_code_or_unnamed()
        {
            var coded = Product("""{"code":"4001","product_name":" "}""");
            var anonymous = Product("""{}""");

            Assert.IsFalse(coded.IsUsable);
            Assert.AreEqual("4001", coded.ToDomain().Name);
            Assert.AreEqual("Unnamed product", anonymous.ToDomain().Name);
            Assert.AreEqual(string.Empty, anonymous.ToDomain().ImageUri);
            Assert.AreEqual(0m, anonymous.ToDomain().NutritionPer100g.Calories);
        }

        [TestMethod]
        public void Serving_needs_a_positive_quantity_and_defaults_its_label()
        {
            Assert.AreEqual("serving", Product("""{"product_name":"Nuts","serving_quantity":30,"serving_size":" "}""").ToDomain().Serving!.Label);
            Assert.IsNull(Product("""{"product_name":"Nuts","serving_quantity":0,"serving_size":"none"}""").ToDomain().Serving);
        }

        [TestMethod]
        public void Invalid_values_are_ignored_and_estimates_fill_gaps()
        {
            var product = Product("""
                {"product_name":"Odd","nutriments":{
                    "energy-kcal_100g":-5,
                    "energy_100g":"418.4",
                    "proteins_100g":"n/a",
                    "carbohydrates_100g":true,
                    "fat_100g":"-1",
                    "iron_100g":null,
                    "calcium_100g":"0.12"},
                 "nutriments_estimated":{"proteins_100g":3.5,"fat_100g":1,"fiber_100g":"2","iron_100g":0.01}}
                """);

            var n = product.ToDomain().NutritionPer100g;

            // Negative kcal is ignored, the kJ value is converted instead.
            Assert.AreEqual(100m, n.Calories);
            Assert.AreEqual(3.5m, n.Protein);
            Assert.AreEqual(0m, n.Carbs);
            Assert.AreEqual(1m, n.Fat);
            Assert.AreEqual(2m, n.Fiber);
            Assert.AreEqual(120m, n.Micronutrients.Get(Micronutrient.Calcium));
            // Micronutrient estimates are not used.
            Assert.IsFalse(n.Micronutrients.Has(Micronutrient.Iron));
        }
    }
}
