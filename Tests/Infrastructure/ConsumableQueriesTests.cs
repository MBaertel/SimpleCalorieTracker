using ApplicationLibrary.Persistence.Consumables;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;
using Tests.Data;

namespace Tests.Infrastructure
{
    [TestClass]
    public class ConsumableQueriesTests
    {
        private static (IConsumableRepository repo, IConsumableQueries queries) Create()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            return (new EFConsumableRepository(ctx), new EFConsumableQueries(ctx));
        }

        [TestMethod]
        public async Task Search_starts_with_finds_meal()
        {
            var (repo, queries) = Create();
            await repo.Add(ConsumableData.CreateMeal("Breakfast"));

            var results = await queries.Search("Break", StringComparisonType.StartsWith);

            Assert.AreEqual(1, results.Count);
            Assert.AreEqual(ConsumableKind.Meal, results[0].Kind);
            Assert.IsNull(results[0].NutritionPer100g);
        }

        [TestMethod]
        public async Task Search_ends_with()
        {
            var (repo, queries) = Create();
            await repo.Add(ConsumableData.CreateFood("Green Apple"));
            await repo.Add(ConsumableData.CreateFood("Apple Pie"));

            var results = await queries.Search("Apple", StringComparisonType.EndsWith);

            Assert.AreEqual(1, results.Count);
            Assert.AreEqual("Green Apple", results[0].Name);
        }

        [TestMethod]
        public async Task Search_contains()
        {
            var (repo, queries) = Create();
            await repo.Add(ConsumableData.CreateFood("Green Apple Slices"));
            await repo.Add(ConsumableData.CreateFood("Banana"));

            var results = await queries.Search("Apple", StringComparisonType.Contains);

            Assert.AreEqual(1, results.Count);
            Assert.AreEqual("Green Apple Slices", results[0].Name);
        }

        [TestMethod]
        public async Task Search_food_includes_nutrition()
        {
            var (repo, queries) = Create();
            await repo.Add(ConsumableData.CreateFood("Apple"));

            var results = await queries.Search("Apple");

            Assert.AreEqual(1, results.Count);
            Assert.AreEqual(ConsumableKind.Food, results[0].Kind);
            Assert.AreEqual(100m, results[0].NutritionPer100g?.Calories);
        }
    }
}
