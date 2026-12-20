using ApplicationLibrary.Foods;
using Domain.Foods;
using Domain.Types;

namespace Tests.Application
{
    /// <summary>Two online sources: packaged products (with barcodes) and raw ingredients; both saved as <see cref="Food"/>.</summary>
    [TestClass]
    public class FoodSourcesTests
    {
        private static Food RawOats() =>
            new(Guid.NewGuid(), "Oats, rolled", "Cereal Grains and Pasta", "", new Nutrition(379, 13, 68, 6.5m, 1, 0, 10), kind: FoodKind.Raw)
            {
                SourceId = "usda:173904",
            };

        [TestMethod]
        public async Task Each_kind_is_searched_in_its_own_source()
        {
            var app = new TestApp();
            app.Online.Products["1"] = new Food(Guid.NewGuid(), "Oat bar", null, "", new Nutrition(420, 8, 60, 15, 20, 0.2m, 5), "1");
            app.RawOnline.Products["oats"] = RawOats();

            Assert.AreEqual("Fake DB", app.Lookup.OnlineSourceName);
            Assert.AreEqual("Fake USDA", app.Lookup.SourceName(FoodKind.Raw));
            Assert.AreEqual("Oat bar", (await app.Lookup.SearchOnlineAsync("oat")).Single().Name);
            Assert.AreEqual("Oats, rolled", (await app.Lookup.SearchOnlineAsync("oat", FoodKind.Raw)).Single().Name);
            Assert.AreEqual(0, (await app.Lookup.SearchOnlineAsync("oa", FoodKind.Raw)).Count); // too short
        }

        [TestMethod]
        public async Task A_raw_ingredient_is_imported_once_with_its_measures()
        {
            var app = new TestApp();
            app.RawOnline.Details["usda:173904"] = new List<Serving> { new("cup", 81), new("handful", 30) };

            var saved = await app.Lookup.ImportAsync(RawOats());
            Assert.AreEqual(1, app.RawOnline.Completions);
            Assert.AreEqual(0, app.Online.Completions);
            Assert.AreEqual(Math.Round(81 / 236.588m, 6), saved.DensityGramsPerMl);

            var again = await app.Lookup.ImportAsync(RawOats()); // a fresh search result for the same food
            Assert.AreEqual(saved.Id, again.Id);
            Assert.AreEqual(1, app.RawOnline.Completions);
            Assert.AreEqual(1, (await app.ConsumableQueries.Search("Oats")).Count);

            var loaded = (Food)(await app.Consumables.Get(saved.Id))!;
            Assert.AreEqual(FoodKind.Raw, loaded.Kind);
            Assert.AreEqual("usda:173904", loaded.SourceId);
            Assert.AreEqual("handful", loaded.Portions.Single().Label);
            Assert.AreEqual(81m, Math.Round(loaded.Measures.Find("cup")!.Grams));
            Assert.AreEqual(FoodKind.Raw, (await app.ConsumableQueries.FindBySourceId("usda:173904"))!.FoodKind);
            Assert.IsNull(await app.ConsumableQueries.FindBySourceId("usda:1"));
        }

        [TestMethod]
        public async Task A_lookup_without_sources_finds_nothing_online()
        {
            var app = new TestApp();
            var lookup = new FoodLookupService(app.Consumables, app.ConsumableQueries, Array.Empty<IOnlineFoodDatabase>(), new NoOnlineFoodCache());
            Assert.AreEqual("the online database", lookup.OnlineSourceName);
            Assert.IsNull(lookup.SourceName(FoodKind.Raw));
            Assert.IsNull(await lookup.FindByBarcodeAsync("123"));
            Assert.AreEqual(0, (await lookup.SearchOnlineAsync("oats", FoodKind.Raw)).Count);
            var saved = await lookup.ImportAsync(RawOats());
            Assert.IsNotNull(await app.Consumables.Get(saved.Id));
        }

        [TestMethod]
        public async Task Ingredients_keep_the_amount_as_entered()
        {
            var app = new TestApp();
            var oats = RawOats();
            oats.DensityGramsPerMl = 0.3424m;
            var milk = new Food(Guid.NewGuid(), "Milk", null, "", new Nutrition(64, 3.4m, 4.8m, 3.6m, 4.8m, 0.1m, 0), "4001", kind: FoodKind.Packaged)
            {
                PackageGrams = 1000,
            };
            var meal = new Meal(Guid.NewGuid(), "Porridge", null, "", new[]
            {
                new Ingredient(oats, 121.5m, new Amount(1.5m, "cup")),
                new Ingredient(milk, 250, new Amount(0.25m, "package")),
                new Ingredient(oats, 10),
            });
            Assert.IsNotNull(await app.Consumables.Add(meal));

            var loaded = (Meal)(await app.Consumables.Get(meal.Id))!;
            Assert.AreEqual(new Amount(1.5m, "cup"), loaded.Ingredients[0].Amount);
            Assert.AreEqual("1½ cups", loaded.Ingredients[0].AmountText);
            Assert.AreEqual("¼ package", loaded.Ingredients[1].AmountText);
            Assert.IsNull(loaded.Ingredients[2].Amount);
            Assert.AreEqual("10 g", loaded.Ingredients[2].AmountText);
            var loadedMilk = (Food)loaded.Ingredients[1].Consumable;
            Assert.AreEqual(1000m, loadedMilk.PackageGrams);
            Assert.AreEqual(FoodKind.Packaged, loadedMilk.Kind);

            // Changing a food's measures later doesn't change the meal: the weight counts.
            loadedMilk.PackageGrams = 500;
            Assert.IsTrue(await app.Consumables.Update(loadedMilk));
            loaded = (Meal)(await app.Consumables.Get(meal.Id))!;
            Assert.AreEqual(250m, loaded.Ingredients[1].Grams);
            Assert.AreEqual(500m, ((Food)(await app.Consumables.Get(milk.Id))!).PackageGrams);
        }
    }
}
