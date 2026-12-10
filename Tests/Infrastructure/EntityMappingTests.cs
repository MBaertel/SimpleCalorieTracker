using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using Domain.Types;
using Infrastructure.Persistence.Conversion;
using Infrastructure.Persistence.Entities;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;

namespace Tests.Infrastructure
{
    /// <summary>Mapping between stored rows and domain objects, including rows the app itself wouldn't write.</summary>
    [TestClass]
    public class EntityMappingTests
    {
        [TestMethod]
        public async Task Food_row_without_nutrition_or_with_an_empty_serving_maps_to_defaults()
        {
            var repo = new EFConsumableRepository(TestDbFactory.CreateSqliteContext());
            var row = new ConsumableEntity { Id = Guid.NewGuid(), Name = "Mystery", ConsumableType = ConsumableType.Food, ServingGrams = 0, ServingLabel = "cup" };

            var food = (Food)await row.ToDomain(repo);

            Assert.AreEqual(0m, food.NutritionPer100g.Calories);
            Assert.IsNull(food.Serving);
        }

        [TestMethod]
        public void Serving_without_a_label_is_called_serving()
        {
            var row = new ConsumableEntity { ServingGrams = 30 };

            Assert.AreEqual("serving", row.Serving!.Label);
            Assert.AreEqual(30m, row.Serving.Grams);
            Assert.IsNull(new ConsumableEntity { ServingLabel = "cup" }.Serving);
        }

        [TestMethod]
        public async Task Row_of_unknown_type_cannot_be_mapped()
        {
            var repo = new EFConsumableRepository(TestDbFactory.CreateSqliteContext());
            var row = new ConsumableEntity { Id = Guid.NewGuid(), Name = "Broken", ConsumableType = (ConsumableType)99 };

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => row.ToDomain(repo));
        }

        [TestMethod]
        public async Task Meal_skips_ingredients_whose_consumable_is_gone()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFConsumableRepository(ctx);
            var oats = new Food(Guid.NewGuid(), "Oats", null, "", new Nutrition(370, 13, 60, 7, 1, 0, 10));
            await repo.Add(oats);
            var row = new ConsumableEntity
            {
                Id = Guid.NewGuid(),
                Name = "Porridge",
                ConsumableType = ConsumableType.Meal,
                Portions = 2,
                IngredientEntities =
                {
                    new IngredientEntity { Id = Guid.NewGuid(), ConsumableId = oats.Id, Grams = 80 },
                    new IngredientEntity { Id = Guid.NewGuid(), ConsumableId = Guid.NewGuid(), Grams = 200 },
                },
            };

            var meal = (Meal)await row.ToDomain(repo);

            Assert.AreEqual(1, meal.Ingredients.Count);
            Assert.AreEqual("Oats", meal.Ingredients[0].Consumable.Name);
            Assert.AreEqual(40m, meal.PortionGrams);
            Assert.IsNull(row.IngredientEntities[1].Consumable);
        }

        [TestMethod]
        public async Task Search_supports_every_comparison_and_rejects_unknown_ones()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFConsumableRepository(ctx);
            await repo.Add(new Food(Guid.NewGuid(), "Greek yogurt", "plain", "img://y", new Nutrition(97, 9, 4, 5, 4, 0.1m, 0), "400"));
            await repo.Add(new Meal(Guid.NewGuid(), "Yogurt bowl", null, ""));
            var queries = new EFConsumableQueries(ctx);

            Assert.AreEqual(1, (await queries.Search("Greek", StringComparisonType.StartsWith)).Count);
            Assert.AreEqual(1, (await queries.Search("yogurt", StringComparisonType.EndsWith)).Count);
            var contains = await queries.Search("ogur", StringComparisonType.Contains);
            Assert.AreEqual(2, contains.Count);

            var food = contains.Single(x => x.Kind == ConsumableKind.Food);
            Assert.AreEqual("plain", food.Description);
            Assert.AreEqual("img://y", food.ImageUri);
            Assert.AreEqual("400", food.Barcode);
            var meal = contains.Single(x => x.Kind == ConsumableKind.Meal);
            Assert.IsNull(meal.NutritionPer100g);
            Assert.IsNull(meal.Serving);

            // Search ignores case.
            Assert.AreEqual(1, (await queries.Search("greek", StringComparisonType.StartsWith)).Count);
            Assert.AreEqual(1, (await queries.Search("YOGURT", StringComparisonType.EndsWith)).Count);
            Assert.AreEqual(2, (await queries.Search("OGUR", StringComparisonType.Contains)).Count);
            Assert.AreEqual(1, (await queries.Search("yogurt b", StringComparisonType.StartsWith)).Count);
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => queries.Search("x", (StringComparisonType)42));
        }

        [TestMethod]
        public async Task Summary_serving_defaults_its_label_and_ignores_zero_grams()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            ctx.Consumables.Add(new ConsumableEntity { Id = Guid.NewGuid(), Name = "Unlabelled", ConsumableType = ConsumableType.Food, ServingGrams = 40, Barcode = "1" });
            ctx.Consumables.Add(new ConsumableEntity { Id = Guid.NewGuid(), Name = "Weightless", ConsumableType = ConsumableType.Food, ServingGrams = 0, ServingLabel = "cup", Barcode = "2" });
            await ctx.SaveChangesAsync();
            var queries = new EFConsumableQueries(ctx);

            var unlabelled = await queries.FindByBarcode("1");
            Assert.AreEqual("serving", unlabelled!.Serving!.Label);
            Assert.IsNull((await queries.FindByBarcode("2"))!.Serving);
            Assert.IsNull(await queries.FindByBarcode("3"));
        }

        private static MicronutrientAmounts Read(string json) =>
            (MicronutrientAmounts)MicronutrientAmountsConversion.Converter.ConvertFromProvider(json)!;

        [TestMethod]
        [DataRow("")]
        [DataRow("  ")]
        [DataRow("{}")]
        [DataRow("null")]
        public void Micronutrient_column_without_data_reads_as_empty(string json)
        {
            Assert.IsTrue(Read(json).IsEmpty);
        }

        [TestMethod]
        public void Micronutrient_column_skips_unknown_names_and_round_trips_exact_decimals()
        {
            var amounts = Read("""{"Iron":"9.80","Unobtainium":"1","VitaminD":"4.1"}""");

            Assert.AreEqual(2, amounts.Values.Count);
            Assert.AreEqual(9.80m, amounts.Get(Micronutrient.Iron));

            var json = (string)MicronutrientAmountsConversion.Converter.ConvertToProvider(amounts)!;
            Assert.AreEqual(amounts, Read(json));
            Assert.AreEqual("{}", MicronutrientAmountsConversion.Converter.ConvertToProvider(MicronutrientAmounts.Empty));
        }

        [TestMethod]
        public void Micronutrient_comparer_compares_by_value()
        {
            var a = Read("""{"Iron":"2"}""");
            var b = Read("""{"Iron":"2"}""");
            var comparer = MicronutrientAmountsConversion.Comparer;

            Assert.IsTrue(comparer.Equals(a, b));
            Assert.IsFalse(comparer.Equals(a, MicronutrientAmounts.Empty));
            Assert.AreEqual(comparer.GetHashCode(a), comparer.GetHashCode(b));
            Assert.AreSame(a, comparer.Snapshot(a));
        }
    }
}
