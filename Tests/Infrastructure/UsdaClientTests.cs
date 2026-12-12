using ApplicationLibrary.Foods;
using Domain.Foods;
using Domain.Types;
using Infrastructure.Services.WebServices.Usda;
using System.Net;
using System.Text;

namespace Tests.Infrastructure
{
    /// <summary>USDA FoodData Central, with responses shaped like the real API's.</summary>
    [TestClass]
    public class UsdaClientTests
    {
        private sealed class Handler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, (HttpStatusCode, string)> _respond;
            public Handler(Func<HttpRequestMessage, (HttpStatusCode, string)> respond) => _respond = respond;
            public List<Uri> Requests { get; } = new();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request.RequestUri!);
                var (status, body) = _respond(request);
                return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
            }
        }

        // An SR Legacy food (energy 208, sugars 269, fiber 291) and a Foundation food (Atwater energy only, 269.3, 293).
        private const string SearchJson = """
            {"totalHits":2,"foods":[
              {"fdcId":173904,"description":"Cereals, oats, regular and quick, not fortified, dry","dataType":"SR Legacy","foodCategory":"Breakfast Cereals",
               "foodNutrients":[
                 {"nutrientId":1008,"nutrientName":"Energy","nutrientNumber":"208","unitName":"KCAL","value":379},
                 {"nutrientId":1062,"nutrientName":"Energy","nutrientNumber":"268","unitName":"KJ","value":1586},
                 {"nutrientId":1003,"nutrientName":"Protein","nutrientNumber":"203","unitName":"G","value":13.15},
                 {"nutrientId":1004,"nutrientName":"Total lipid (fat)","nutrientNumber":"204","unitName":"G","value":6.52},
                 {"nutrientId":1005,"nutrientName":"Carbohydrate, by difference","nutrientNumber":"205","unitName":"G","value":67.7},
                 {"nutrientId":2000,"nutrientName":"Total Sugars","nutrientNumber":"269","unitName":"G","value":0.99},
                 {"nutrientId":1079,"nutrientName":"Fiber, total dietary","nutrientNumber":"291","unitName":"G","value":10.1},
                 {"nutrientId":1093,"nutrientName":"Sodium, Na","nutrientNumber":"307","unitName":"MG","value":6},
                 {"nutrientId":1089,"nutrientName":"Iron, Fe","nutrientNumber":"303","unitName":"MG","value":4.25},
                 {"nutrientId":1103,"nutrientName":"Selenium, Se","nutrientNumber":"317","unitName":"UG","value":28.9},
                 {"nutrientId":9999,"nutrientName":"Beta-glucan","nutrientNumber":"","unitName":"G","value":4}],
               "foodMeasures":[]},
              {"fdcId":2346396,"description":"Oats, whole grain, rolled, old fashioned","dataType":"Foundation","foodCategory":"Cereal Grains and Pasta",
               "foodNutrients":[
                 {"nutrientId":2047,"nutrientName":"Energy (Atwater General Factors)","nutrientNumber":"957","unitName":"KCAL","value":381.6},
                 {"nutrientId":2048,"nutrientName":"Energy (Atwater Specific Factors)","nutrientNumber":"958","unitName":"KCAL","value":378.9},
                 {"nutrientId":1063,"nutrientName":"Sugars, Total","nutrientNumber":"269.3","unitName":"G","value":1.1},
                 {"nutrientId":2033,"nutrientName":"Total dietary fiber (AOAC 2011.25)","nutrientNumber":"293","unitName":"G","value":10.4}]},
              {"fdcId":1,"description":"No energy","foodNutrients":[{"nutrientNumber":"203","unitName":"G","value":1}]},
              {"fdcId":2,"description":"  ","foodNutrients":[{"nutrientNumber":"208","unitName":"KCAL","value":1}]}
            ]}
            """;

        private const string SrLegacyDetailsJson = """
            {"fdcId":173904,"description":"Cereals, oats","dataType":"SR Legacy",
             "foodPortions":[
               {"id":93455,"gramWeight":27.0,"sequenceNumber":2,"amount":0.33,"modifier":"cup","measureUnit":{"id":9999,"name":"undetermined","abbreviation":"undetermined"}},
               {"id":93454,"gramWeight":81.0,"sequenceNumber":1,"amount":1.0,"modifier":"cup","measureUnit":{"id":9999,"name":"undetermined","abbreviation":"undetermined"}},
               {"id":1,"gramWeight":28.0,"sequenceNumber":3,"amount":1.0,"modifier":"oz","measureUnit":{"id":9999,"name":"undetermined"}},
               {"id":2,"gramWeight":0,"sequenceNumber":4,"amount":1.0,"modifier":"nothing"}]}
            """;

        private const string FoundationDetailsJson = """
            {"fdcId":748967,"description":"Eggs, Grade A, Large, egg whole","dataType":"Foundation",
             "foodPortions":[
               {"id":1,"gramWeight":50.0,"sequenceNumber":1,"amount":1.0,"modifier":"","measureUnit":{"id":1121,"name":"RACC","abbreviation":"RACC"}},
               {"id":2,"gramWeight":50.3,"sequenceNumber":2,"amount":1.0,"modifier":"whole without shell","measureUnit":{"id":1000,"name":"egg","abbreviation":"egg"}},
               {"id":4,"gramWeight":61,"sequenceNumber":5,"amount":1.0,"modifier":"jumbo","measureUnit":{"id":1000,"name":"egg","abbreviation":"egg"}},
               {"id":3,"gramWeight":243,"sequenceNumber":3,"amount":1.0,"measureUnit":{"id":1000,"name":"cup","abbreviation":"cup"}}]}
            """;

        private static (UsdaFoodDataClient Client, Handler Handler) Client(Func<HttpRequestMessage, (HttpStatusCode, string)> respond, string? key = null)
        {
            var handler = new Handler(respond);
            return (new UsdaFoodDataClient(new HttpClient(handler), new InMemoryFoodSourceSettings { UsdaApiKey = key }), handler);
        }

        [TestMethod]
        public async Task Search_maps_both_data_sets_and_skips_unusable_foods()
        {
            var (client, handler) = Client(_ => (HttpStatusCode.OK, SearchJson));
            Assert.AreEqual(FoodKind.Raw, ((IOnlineFoodDatabase)client).Kind);
            Assert.AreEqual("USDA FoodData Central", client.Name);

            var foods = await client.Search("oats", 5);

            Assert.AreEqual(2, foods.Count);
            var legacy = foods[0];
            Assert.AreEqual("Cereals, oats, regular and quick, not fortified, dry", legacy.Name);
            Assert.AreEqual("Breakfast Cereals", legacy.Description);
            Assert.AreEqual(FoodKind.Raw, legacy.Kind);
            Assert.AreEqual("usda:173904", legacy.SourceId);
            Assert.IsNull(legacy.Barcode);
            var n = legacy.NutritionPer100g;
            Assert.AreEqual(379m, n.Calories);
            Assert.AreEqual(13.15m, n.Protein);
            Assert.AreEqual(67.7m, n.Carbs);
            Assert.AreEqual(6.52m, n.Fat);
            Assert.AreEqual(0.99m, n.Sugar);
            Assert.AreEqual(10.1m, n.Fiber);
            Assert.AreEqual(0.015m, n.Salt); // 6 mg sodium × 2.5
            Assert.AreEqual(4.25m, n.Micronutrients.Get(Micronutrient.Iron));
            Assert.AreEqual(28.9m, n.Micronutrients.Get(Micronutrient.Selenium));

            var foundation = foods[1].NutritionPer100g;
            Assert.AreEqual(378.9m, foundation.Calories); // the specific Atwater factors first
            Assert.AreEqual(1.1m, foundation.Sugar);
            Assert.AreEqual(10.4m, foundation.Fiber);

            var uri = handler.Requests.Single().AbsoluteUri;
            StringAssert.Contains(uri, "/fdc/v1/foods/search?query=oats");
            StringAssert.Contains(uri, "dataType=Foundation%2CSR%20Legacy");
            StringAssert.Contains(uri, "pageSize=5");
            StringAssert.Contains(uri, "api_key=DEMO_KEY");
            Assert.IsNull(await client.GetByBarcode("123"));
        }

        [TestMethod]
        public async Task Energy_falls_back_to_kilojoules()
        {
            var (client, _) = Client(_ => (HttpStatusCode.OK,
                """{"foods":[{"fdcId":5,"description":"Broth","foodNutrients":[{"nutrientNumber":"268","unitName":"KJ","value":41.84}]}]}"""));
            Assert.AreEqual(10m, (await client.Search("broth")).Single().NutritionPer100g.Calories);
        }

        [TestMethod]
        public async Task Completing_a_food_adds_its_household_measures()
        {
            var (client, handler) = Client(r => (HttpStatusCode.OK, r.RequestUri!.AbsolutePath.EndsWith("/173904") ? SrLegacyDetailsJson : FoundationDetailsJson), key: " my-key ");

            var oats = new Food(Guid.NewGuid(), "Oats", null, "", new Nutrition(379, 13, 68, 7, 1, 0, 10), kind: FoodKind.Raw) { SourceId = "usda:173904" };
            await client.CompleteAsync(oats);
            Assert.AreEqual(Math.Round(81 / 236.588m, 6), oats.DensityGramsPerMl); // 1 cup = 81 g
            Assert.AreEqual(81m, Math.Round(oats.Measures.Find("cup")!.Grams));
            Assert.AreEqual(0, oats.Portions.Count); // "oz" is a weight, already offered
            StringAssert.Contains(handler.Requests.Single().ToString(), "/fdc/v1/food/173904?api_key=my-key");

            var egg = new Food(Guid.NewGuid(), "Egg", null, "", new Nutrition(143, 12, 1, 10, 0, 0, 0), kind: FoodKind.Raw) { SourceId = "usda:748967" };
            await client.CompleteAsync(egg);
            CollectionAssert.AreEqual(new[] { "egg (whole without shell)", "jumbo egg" }, egg.Portions.Select(x => x.Label).ToArray());
            Assert.AreEqual(50.3m, egg.Portions[0].Grams);
            Assert.AreEqual(Math.Round(243 / 236.588m, 6), egg.DensityGramsPerMl);
            Assert.AreEqual("2 eggs (whole without shell)", egg.Measures[0].Format(2));

            // Not a USDA food: nothing to fetch.
            var own = new Food(Guid.NewGuid(), "Mine", null, "", new Nutrition(1, 0, 0, 0, 0, 0, 0));
            await client.CompleteAsync(own);
            Assert.AreEqual(2, handler.Requests.Count);
        }

        [TestMethod]
        public async Task A_failed_details_request_still_saves_the_food()
        {
            var (client, _) = Client(_ => (HttpStatusCode.TooManyRequests, "{}"));
            var oats = new Food(Guid.NewGuid(), "Oats", null, "", new Nutrition(379, 13, 68, 7, 1, 0, 10), kind: FoodKind.Raw) { SourceId = "usda:1" };
            Assert.AreSame(oats, await client.CompleteAsync(oats));
            Assert.IsNull(oats.DensityGramsPerMl);
        }

        [TestMethod]
        public async Task Refusals_are_reported_and_errors_give_no_results()
        {
            var limited = await Assert.ThrowsExceptionAsync<FoodSourceRefusedException>(() =>
                Client(_ => (HttpStatusCode.TooManyRequests, "{}")).Client.Search("oats"));
            Assert.IsTrue(limited.LimitReached);
            Assert.AreEqual("USDA FoodData Central", limited.SourceName);

            var refused = await Assert.ThrowsExceptionAsync<FoodSourceRefusedException>(() =>
                Client(_ => (HttpStatusCode.Forbidden, "{}")).Client.Search("oats"));
            Assert.IsFalse(refused.LimitReached);

            Assert.AreEqual(0, (await Client(_ => (HttpStatusCode.InternalServerError, "oops")).Client.Search("oats")).Count);
        }
    }
}
