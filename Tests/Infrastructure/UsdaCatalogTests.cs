using Domain.Foods;
using Domain.Types;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Tests.Application;

namespace Tests.Infrastructure
{
    /// <summary>The built-in raw-ingredient catalog from USDA FoodData Central.</summary>
    [TestClass]
    public class UsdaCatalogTests
    {
        private static readonly Lazy<IReadOnlyList<Food>> Catalog = new(UsdaCatalogSeeder.LoadCatalog);

        private static Food Find(string sourceId) => Catalog.Value.Single(x => x.SourceId == sourceId);

        [TestMethod]
        public void The_catalog_is_comprehensive_and_sane()
        {
            var foods = Catalog.Value;
            Assert.IsTrue(foods.Count > 2000, $"{foods.Count} foods");
            Assert.AreEqual(foods.Count, foods.Select(x => x.SourceId).Distinct().Count());
            Assert.IsTrue(foods.All(x => x.IsCatalog && x.Kind == FoodKind.Raw && x.SourceId!.StartsWith("usda:")));
            Assert.IsTrue(foods.All(x => x.NutritionPer100g.Calories is >= 0 and <= 902), "energy per 100 g");
            Assert.IsTrue(foods.All(x => x.NutritionPer100g.Protein + x.NutritionPer100g.Carbs + x.NutritionPer100g.Fat <= 101), "macros per 100 g");
            Assert.IsTrue(foods.Count(x => x.DensityGramsPerMl != null) > 1000, "most have cup and spoon sizes");
            Assert.IsFalse(foods.Any(x => x.Name.Contains("Babyfood", StringComparison.OrdinalIgnoreCase)));

            // A spread of everyday ingredients.
            foreach (var name in new[] { "Spices, basil, dried", "Oil, olive, salad or cooking", "Honey", "Butter, salted",
                         "Wheat flour, white, all-purpose, enriched, bleached", "Garlic, raw", "Onions, raw", "Bananas, raw",
                         "Chicken, broiler or fryers, breast, skinless, boneless, meat only, raw", "Rice, white, long-grain, regular, raw, enriched" })
                Assert.IsTrue(foods.Any(x => x.Name == name), name);
        }

        [TestMethod]
        public void Catalog_foods_have_measures_and_micronutrients()
        {
            var oats = Find("usda:173904"); // Cereals, oats, regular and quick, not fortified, dry
            Assert.AreEqual(379m, oats.NutritionPer100g.Calories);
            Assert.AreEqual(81m, Math.Round(oats.Measures.Find("cup")!.Grams));
            Assert.IsNotNull(oats.NutritionPer100g.Micronutrients.Get(Micronutrient.Iron));
            Assert.AreEqual("Breakfast Cereals", oats.Description);

            var basil = Catalog.Value.Single(x => x.Name == "Spices, basil, dried");
            Assert.IsNotNull(basil.Measures.Find("tsp"));

            var egg = Catalog.Value.First(x => x.Name.StartsWith("Egg, whole, raw, fresh"));
            Assert.IsTrue(egg.Portions.Any(x => x.Label.Contains("large")), string.Join(", ", egg.Portions.Select(x => x.Label)));
        }

        [TestMethod]
        public async Task Seeding_adds_the_catalog_once_and_respects_the_users_changes()
        {
            var app = new TestApp();
            var imported = await app.Lookup.ImportAsync(new Food(Guid.NewGuid(), "My oats", null, "", new Nutrition(379, 13, 68, 7, 1, 0, 10), kind: FoodKind.Raw)
            {
                SourceId = "usda:173904",
            });

            var added = await UsdaCatalogSeeder.SeedAsync(app.Db);
            Assert.AreEqual(Catalog.Value.Count - 1, added); // the user's own copy of the oats is kept
            Assert.AreEqual("My oats", (await app.ConsumableQueries.FindBySourceId("usda:173904"))!.Name);
            Assert.AreEqual(0, await UsdaCatalogSeeder.SeedAsync(app.Db));

            // A deleted catalog food stays deleted…
            var basil = (await app.ConsumableQueries.Search("Spices, basil, dried")).Single();
            Assert.IsTrue(basil.IsCatalog);
            Assert.IsTrue(await app.Consumables.Delete(basil.Id));
            Assert.AreEqual(0, await UsdaCatalogSeeder.SeedAsync(app.Db));
            // …until a new catalog version, which adds what's missing.
            (await app.Db.DataSeeds.SingleAsync()).Version = 0;
            await app.Db.SaveChangesAsync();
            Assert.AreEqual(1, await UsdaCatalogSeeder.SeedAsync(app.Db));
            Assert.AreEqual(UsdaCatalogSeeder.CatalogVersion, (await app.Db.DataSeeds.SingleAsync()).Version);

            // A seeded food loads with its measures.
            var oats = (Food)(await app.Consumables.Get((await app.ConsumableQueries.FindBySourceId("usda:2346396"))!.Id))!;
            Assert.IsTrue(oats.IsCatalog);
            Assert.AreEqual(FoodKind.Raw, oats.Kind);
            Assert.IsFalse(imported.IsCatalog);
        }
    }
}
