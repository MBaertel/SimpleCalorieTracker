using ApplicationLibrary.Foods;
using Domain.Foods;
using Domain.Types;
using Infrastructure.Services.Repositories.EF;
using Tests.Application;

namespace Tests.Infrastructure
{
    [TestClass]
    public class OnlineFoodCacheTests
    {
        private static Food Product(string name, string barcode, string? brand = null) =>
            new(Guid.NewGuid(), name, brand, $"https://images.example/{barcode}.jpg", new Nutrition(100, 1, 2, 3, 4, 0.5m, 6), barcode);

        [TestMethod]
        public void The_app_keeps_up_to_2000_products()
        {
            Assert.AreEqual(2000, new TestApp().OnlineCache.Capacity);
            Assert.AreEqual(2000, EFOnlineFoodCache.DefaultCapacity);
        }

        [TestMethod]
        public async Task A_kept_product_comes_back_whole()
        {
            var cache = new TestApp().OnlineCache;
            var food = new Food(Guid.NewGuid(), "Skyr", "Arla", "https://images.example/skyr.jpg",
                new Nutrition(63, 11, 4, 0.2m, 4, 0.1m, 0, MicronutrientAmounts.From(new[] { new KeyValuePair<Micronutrient, decimal>(Micronutrient.Calcium, 120) })),
                "4001", new Serving("cup", 150))
            {
                PackageGrams = 450,
                DensityGramsPerMl = 1.05m,
                Portions = { new Serving("spoon", 15) },
                SourceId = "off:4001",
            };

            await cache.StoreAsync(new[] { food });
            var kept = (await cache.FindByBarcodeAsync("4001"))!;

            Assert.AreEqual(food.Id, kept.Id);
            Assert.AreEqual("Skyr", kept.Name);
            Assert.AreEqual("Arla", kept.Description);
            Assert.AreEqual("https://images.example/skyr.jpg", kept.ImageUri);
            Assert.AreEqual(63m, kept.NutritionPer100g.Calories);
            Assert.AreEqual(11m, kept.NutritionPer100g.Protein);
            Assert.AreEqual(120m, kept.NutritionPer100g.Micronutrients.Values[Micronutrient.Calcium]);
            Assert.AreEqual(new Serving("cup", 150), kept.Serving);
            Assert.AreEqual(450m, kept.PackageGrams);
            Assert.AreEqual(1.05m, kept.DensityGramsPerMl);
            Assert.AreEqual("spoon", kept.Portions.Single().Label);
            Assert.AreEqual("off:4001", kept.SourceId);
            Assert.AreEqual(FoodKind.Packaged, kept.Kind);
            Assert.IsNull(await cache.FindByBarcodeAsync("9999"));
        }

        [TestMethod]
        public async Task Search_ignores_case_and_looks_at_the_brand_too()
        {
            var cache = new TestApp().OnlineCache;
            await cache.StoreAsync(new[] { Product("Bircher Müsli", "1", "Seitenbacher"), Product("Cola", "2", "Fritz"), Product("Oat bar", "3") });

            Assert.AreEqual("Bircher Müsli", (await cache.SearchAsync("MÜSLI", FoodKind.Packaged, 10)).Single().Name);
            Assert.AreEqual("Cola", (await cache.SearchAsync("fritz", FoodKind.Packaged, 10)).Single().Name);
            Assert.AreEqual(0, (await cache.SearchAsync("oat", FoodKind.Raw, 10)).Count);
            Assert.AreEqual(0, (await cache.SearchAsync("  ", FoodKind.Packaged, 10)).Count);
            Assert.AreEqual(2, (await cache.SearchAsync("r", FoodKind.Packaged, 2)).Count);
        }

        [TestMethod]
        public async Task Names_starting_with_the_query_come_first_then_the_most_recent()
        {
            var cache = new TestApp().OnlineCache;
            await cache.StoreAsync(new[] { Product("Chocolate oat bar", "1") });
            await cache.StoreAsync(new[] { Product("Oat milk", "2") });
            await cache.StoreAsync(new[] { Product("Crunchy oat bites", "3") });

            var names = (await cache.SearchAsync("oat", FoodKind.Packaged, 10)).Select(x => x.Name).ToArray();

            CollectionAssert.AreEqual(new[] { "Oat milk", "Crunchy oat bites", "Chocolate oat bar" }, names);
        }

        [TestMethod]
        public async Task The_products_seen_longest_ago_make_room()
        {
            var cache = new TestApp(cacheCapacity: 3).OnlineCache;
            await cache.StoreAsync(new[] { Product("A", "1"), Product("B", "2"), Product("C", "3") });
            // Seen again: B is now the most recent (with fresh data).
            await cache.StoreAsync(new[] { Product("B new", "2") });
            await cache.StoreAsync(new[] { Product("D", "4"), Product("E", "5") });

            Assert.AreEqual(3, await cache.CountAsync());
            Assert.IsNull(await cache.FindByBarcodeAsync("1"));
            Assert.IsNull(await cache.FindByBarcodeAsync("3"));
            Assert.AreEqual("B new", (await cache.FindByBarcodeAsync("2"))!.Name);
            Assert.IsNotNull(await cache.FindByBarcodeAsync("4"));
            Assert.IsNotNull(await cache.FindByBarcodeAsync("5"));
        }

        [TestMethod]
        public async Task Foods_without_a_barcode_or_source_are_not_kept_and_duplicates_count_once()
        {
            var cache = new TestApp().OnlineCache;
            var unnamed = new Food(Guid.NewGuid(), "Homemade", null, "", new Nutrition(100, 1, 1, 1, 0, 0, 0));

            await cache.StoreAsync(new[] { unnamed, Product("A", "1"), Product("A again", "1") });

            Assert.AreEqual(1, await cache.CountAsync());
            Assert.AreEqual("A", (await cache.FindByBarcodeAsync("1"))!.Name);
        }

        [TestMethod]
        public async Task Online_search_results_are_kept_and_found_first_next_time()
        {
            var app = new TestApp();
            app.Online.Products["333"] = Product("Oat bar", "333", "Crunchy");
            app.RawOnline.Products["oats"] = new Food(Guid.NewGuid(), "Oats, rolled", null, "", new Nutrition(379, 13, 68, 6.5m, 1, 0, 10), kind: FoodKind.Raw)
            {
                SourceId = "usda:173904",
            };

            Assert.AreEqual(0, (await app.Lookup.SearchRecentAsync("oat")).Count);
            await app.Lookup.SearchOnlineAsync("oat");
            await app.Lookup.SearchOnlineAsync("oat", FoodKind.Raw);
            app.Online.Products.Clear(); // offline, or gone from the database

            Assert.AreEqual("Oat bar", (await app.Lookup.SearchRecentAsync("oa")).Single().Name);
            // Only packaged products are kept; raw ingredients have the built-in catalog.
            Assert.AreEqual(0, (await app.Lookup.SearchRecentAsync("oat", FoodKind.Raw)).Count);
            // Kept, not saved: "My foods" stays empty.
            Assert.AreEqual(0, (await app.ConsumableQueries.Search("")).Count);
            // A kept product is found by its barcode without going online.
            Assert.AreEqual("Oat bar", (await app.Lookup.FindByBarcodeAsync("333"))!.Name);
            Assert.AreEqual(0, app.Online.BarcodeLookups);
        }
    }
}
