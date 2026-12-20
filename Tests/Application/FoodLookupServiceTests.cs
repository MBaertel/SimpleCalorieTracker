using Domain.Foods;
using Domain.Types;
using Tests.Data;

namespace Tests.Application
{
    [TestClass]
    public class FoodLookupServiceTests
    {
        [TestMethod]
        public async Task Saved_foods_are_found_without_going_online()
        {
            var app = new TestApp();
            var yogurt = ConsumableData.CreateFood("Greek yogurt", 97, "4006040001234");
            await app.Consumables.Add(yogurt);

            var found = await app.Lookup.FindByBarcodeAsync(" 4006040001234 ");

            Assert.AreEqual(yogurt.Id, found!.Id);
            Assert.AreEqual(0, app.Online.BarcodeLookups);
        }

        [TestMethod]
        public async Task Scanned_products_are_kept_on_the_device_and_saved_once_imported()
        {
            var app = new TestApp();
            app.Online.Products["123"] = new Food(Guid.NewGuid(), "Skyr", null, "", new Nutrition(63, 11, 4, 0.2m, 4, 0.1m, 0), "123", new Serving("cup", 150));

            var first = await app.Lookup.FindByBarcodeAsync("123");
            var second = await app.Lookup.FindByBarcodeAsync("123");

            // Found again without going online, but not one of the user's foods until it's used.
            Assert.IsNotNull(first);
            Assert.AreEqual(first.Id, second!.Id);
            Assert.AreEqual(1, app.Online.BarcodeLookups);
            Assert.AreEqual(0, (await app.ConsumableQueries.Search("")).Count);

            var saved = await app.Lookup.ImportAsync(second);
            var again = await app.Lookup.ImportAsync(saved);
            Assert.AreEqual(saved.Id, again.Id);
            Assert.AreEqual(150m, ((Food)(await app.Consumables.Get(saved.Id))!).Serving!.Grams);
            Assert.AreEqual(1, (await app.ConsumableQueries.Search("")).Count);
            Assert.AreEqual(saved.Id, (await app.Lookup.FindByBarcodeAsync("123"))!.Id);
        }

        [TestMethod]
        public async Task Unknown_barcodes_and_short_queries_return_nothing()
        {
            var app = new TestApp();
            Assert.IsNull(await app.Lookup.FindByBarcodeAsync("999"));
            Assert.IsNull(await app.Lookup.FindByBarcodeAsync("abc"));
            Assert.AreEqual(0, (await app.Lookup.SearchOnlineAsync("sk")).Count);
        }

        [TestMethod]
        public async Task Importing_a_search_result_twice_keeps_one_copy()
        {
            var app = new TestApp();
            app.Online.Products["555"] = ConsumableData.CreateFood("Oat drink", 46, "555");
            var result = (await app.Lookup.SearchOnlineAsync("oat")).Single();

            var a = await app.Lookup.ImportAsync(result);
            var b = await app.Lookup.ImportAsync(ConsumableData.CreateFood("Oat drink (copy)", 46, "555"));

            Assert.AreEqual(a.Id, b.Id);
        }
    }
}
