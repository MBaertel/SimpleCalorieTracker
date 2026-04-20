using Domain.Foods;
using Infrastructure.Services.Repositories;
using Infrastructure.Services.Repositories.EF;
using Infrastructure.Services.Repositories.Enum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tests.Data;

namespace Tests.Infrastructure
{
    [TestClass]
    public class ConsumableRepositoryTests
    {
        private IConsumableRepository GetRepo()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            return new EFConsumableRepository(ctx);
        }

        [TestMethod]
        public async Task InsertConsumable_return_id()
        {
            var repo = GetRepo();
            var food = ConsumableData.CreateFood();

            var id = await repo.InsertConsumable(food);

            Assert.IsNotNull(id);
        }

        [TestMethod]
        public async Task InsertConsumable_return_data()
        {
            var repo = GetRepo();
            var food = ConsumableData.CreateFood();

            var id = await repo.InsertConsumable(food);
            var consumable = await repo.GetConsumable(id.Value);

            Assert.IsNotNull(consumable);
            Assert.AreEqual(food.GetType(), consumable.GetType());
        }

        [TestMethod]
        public async Task GetConsumable_return_food_data()
        {
            var repo = GetRepo();
            var food = ConsumableData.CreateFood();

            var id = await repo.InsertConsumable(food);
            var consumable = await repo.GetConsumable(id.Value);

            Assert.IsNotNull(consumable);
            Assert.IsNotNull(consumable.GetNutrition(100));
            Assert.AreEqual(food.GetType(), consumable.GetType());
        }

        [TestMethod]
        public async Task GetConsumable_return_meal_data()
        {
            var repo = GetRepo();
            var meal = ConsumableData.CreateMeal();

            var id = await repo.InsertConsumable(meal);
            var consumable = await repo.GetConsumable(id.Value);

            Assert.IsNotNull(consumable);
            Assert.IsNotNull(consumable.GetNutrition(100));
            Assert.AreEqual(meal.GetType(), consumable.GetType());
        }

        [TestMethod]
        public async Task GetConsumable_return_meal_data_by_Name()
        {
            var repo = GetRepo();
            var meal = ConsumableData.CreateMeal();

            var id = await repo.InsertConsumable(meal);
            var consumables = await repo.GetByName("Breakfast", StringComparisonType.StarsWith);

            Assert.IsNotNull(consumables);
            Assert.AreEqual(consumables.Count(), 1);
        }

        [TestMethod]
        public async Task UpdateConsumable_food()
        {
            var repo = GetRepo();
            var food = ConsumableData.CreateFood();

            var id = await repo.InsertConsumable(food);
            var consumable = await repo.GetConsumable(id.Value);

            food.Description = "TestDesc";

            await repo.UpdateConsumable(food);
            var consumableAfter = await repo.GetConsumable(id.Value);

            Assert.AreEqual("TestDesc", consumableAfter.Description);
        }

        [TestMethod]
        public async Task UpdateConsumable_meal()
        {
            var repo = GetRepo();
            var meal = ConsumableData.CreateMeal();

            var id = await repo.InsertConsumable(meal);
            var consumable = await repo.GetConsumable(id.Value);

            (consumable as Meal).Ingredients.Clear();

            await repo.UpdateConsumable(consumable);
            var consumableAfter = await repo.GetConsumable(id.Value);

            Assert.AreEqual(0, (consumableAfter as Meal).Ingredients.Count());
        }
    }
}
