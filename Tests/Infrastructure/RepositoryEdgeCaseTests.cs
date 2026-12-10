using Domain.Foods;
using Domain.Health;
using Domain.Tracking;
using Domain.Types;
using Infrastructure.Persistence;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;
using Microsoft.EntityFrameworkCore;

namespace Tests.Infrastructure
{
    /// <summary>
    /// Not-found and failure paths of the EF repositories. Repositories report failures as false/null
    /// instead of throwing, so the callers can show a message.
    /// </summary>
    [TestClass]
    public class RepositoryEdgeCaseTests
    {
        /// <summary>
        /// Closes the in-memory connection: EF reopens it on the next command and finds a fresh, empty database
        /// without tables, so every command fails like a broken database would.
        /// </summary>
        private static CalorieDbContext Broken(CalorieDbContext ctx)
        {
            ctx.Database.GetDbConnection().Close();
            return ctx;
        }

        private sealed class UnknownEntry : TimeSeriesEntry { }

        [TestMethod]
        public async Task Tracking_repository_deletes_every_entry_type_once()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFTrackingRepository(ctx);
            var at = new DateTime(2026, 3, 1, 12, 0, 0);
            TimeSeriesEntry[] entries =
            {
                new IntakeEntry { Timestamp = at, CaloriesConsumed = 300 },
                new ExcersizeEntry { Timestamp = at, Name = "Run", CaloriesBurned = 250 },
                new WeightEntry { Timestamp = at, WeightKg = 80 },
                new StepsEntry { Timestamp = at.Date, Steps = 9000 },
                new SupplementEntry { Timestamp = at, SupplementId = Guid.NewGuid(), Doses = 1 },
            };

            foreach (var entry in entries)
                Assert.IsTrue(await repo.Add(entry), entry.GetType().Name);
            foreach (var entry in entries)
            {
                Assert.IsTrue(await repo.Delete(entry), entry.GetType().Name);
                Assert.IsFalse(await repo.Delete(entry), "already deleted: " + entry.GetType().Name);
            }
        }

        [TestMethod]
        public async Task Tracking_repository_rejects_duplicates_and_unknown_entry_types()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFTrackingRepository(ctx);
            var weight = new WeightEntry { Timestamp = new DateTime(2026, 3, 1), WeightKg = 80 };

            Assert.IsTrue(await repo.Add(weight));
            Assert.IsFalse(await repo.Add(new WeightEntry { Id = weight.Id, Timestamp = weight.Timestamp, WeightKg = 81 }));
            Assert.IsFalse(await repo.Delete(new UnknownEntry()));
            // The failed add left nothing behind: the original can still be deleted.
            Assert.IsTrue(await repo.Delete(weight));
        }

        [TestMethod]
        public async Task Tracking_repository_reports_database_failures()
        {
            var repo = new EFTrackingRepository(Broken(TestDbFactory.CreateSqliteContext()));

            Assert.IsFalse(await repo.Add(new WeightEntry { Timestamp = DateTime.Today, WeightKg = 80 }));
            Assert.IsFalse(await repo.Delete(new WeightEntry()));
        }

        [TestMethod]
        public async Task Schedule_repository_round_trip_and_failures()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFScheduleRepository(ctx);
            var schedule = new WeeklySchedule("Cut", "lighter weekends", new decimal[] { 1600, 2000, 2000, 2000, 2000, 2000, 1600 }) { Id = Guid.NewGuid() };

            Assert.IsTrue(await repo.Add(schedule));
            Assert.AreEqual(7, await ctx.ScheduleEntries.CountAsync(x => x.ScheduleId == schedule.Id));
            ctx.ChangeTracker.Clear();

            var loaded = await repo.Get(schedule.Id);
            Assert.IsNotNull(loaded);
            Assert.AreEqual("Cut", loaded.Name);
            Assert.AreEqual("lighter weekends", loaded.Description);
            Assert.AreEqual(7, loaded.DailyGoals.Count);
            Assert.IsNull(await repo.Get(Guid.NewGuid()));

            // Same id again.
            Assert.IsFalse(await repo.Add(schedule));
            ctx.ChangeTracker.Clear();

            Assert.IsTrue(await repo.Delete(schedule.Id));
            Assert.IsNull(await repo.Get(schedule.Id));
            Assert.IsFalse(await repo.Delete(schedule.Id));
        }

        [TestMethod]
        public async Task Supplement_repository_not_found_duplicates_and_failures()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFSupplementRepository(ctx);
            var zinc = new Supplement(Guid.NewGuid(), "Zinc", "tablet");

            Assert.IsNull(await repo.Get(zinc.Id));
            Assert.IsFalse(await repo.Update(zinc));
            Assert.IsFalse(await repo.Delete(zinc.Id));
            Assert.IsTrue(await repo.Add(zinc));
            Assert.IsFalse(await repo.Add(zinc));

            Broken(ctx);
            Assert.IsFalse(await repo.Add(new Supplement(Guid.NewGuid(), "Iron", "tablet")));
            Assert.IsFalse(await repo.Update(zinc));
            Assert.IsFalse(await repo.Delete(zinc.Id));
        }

        [TestMethod]
        public async Task Supplement_queries_sort_by_name_ignoring_case()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFSupplementRepository(ctx);
            foreach (var name in new[] { "zinc", "Magnesium", "B12" })
                Assert.IsTrue(await repo.Add(new Supplement(Guid.NewGuid(), name, "tablet")));

            var all = await new EFSupplementQueries(ctx).GetAll();

            CollectionAssert.AreEqual(new[] { "B12", "Magnesium", "zinc" }, all.Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public async Task Exercise_library_repository_not_found_duplicates_and_failures()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFExerciseLibraryRepository(ctx);
            var sled = new ExerciseDefinition(Guid.NewGuid(), "Sled push", ExerciseCategory.Strength, MuscleGroups.Legs, 6);

            Assert.IsNull(await repo.Get(sled.Id));
            Assert.IsFalse(await repo.Update(sled));
            Assert.IsFalse(await repo.SetFavourite(sled.Id, true));
            Assert.IsTrue(await repo.Add(sled));
            Assert.IsFalse(await repo.Add(sled));
            Assert.IsTrue(await repo.SetFavourite(sled.Id, true));
            Assert.IsTrue((await repo.Get(sled.Id))!.IsFavourite);

            Broken(ctx);
            Assert.IsFalse(await repo.Add(new ExerciseDefinition(Guid.NewGuid(), "Rope", ExerciseCategory.Cardio, MuscleGroups.Arms, 8)));
            Assert.IsFalse(await repo.Update(sled));
            Assert.IsFalse(await repo.Delete(sled.Id));
            Assert.IsFalse(await repo.SetFavourite(sled.Id, false));
        }

        [TestMethod]
        public async Task Exercise_plan_repository_not_found_duplicates_and_failures()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFExercisePlanRepository(ctx);
            var session = new PlannedExercise(Guid.NewGuid(), "Bike", new[] { DayOfWeek.Monday }) { DurationMinutes = 30 };

            Assert.IsNull(await repo.Get(session.Id));
            Assert.IsFalse(await repo.Update(session));
            Assert.IsFalse(await repo.Delete(session.Id));
            Assert.IsTrue(await repo.Add(session));
            Assert.IsFalse(await repo.Add(session));

            Broken(ctx);
            Assert.IsFalse(await repo.Add(new PlannedExercise(Guid.NewGuid(), "Swim", new[] { DayOfWeek.Friday })));
            Assert.IsFalse(await repo.Update(session));
            Assert.IsFalse(await repo.Delete(session.Id));
        }

        [TestMethod]
        public async Task Goal_and_profile_repositories_report_database_failures()
        {
            var ctx = Broken(TestDbFactory.CreateSqliteContext());

            Assert.IsFalse(await new EFGoalRepository(ctx).Save(UserGoals.Default, new DateTime(2026, 1, 1)));
            Assert.IsFalse(await new EFHealthProfileRepository(ctx).Save(new HealthProfile()));
        }

        [TestMethod]
        public async Task Goal_history_rows_get_their_own_ids()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFGoalRepository(ctx);
            Assert.IsTrue(await repo.Save(UserGoals.Default, new DateTime(2026, 1, 1)));
            Assert.IsTrue(await repo.Save(UserGoals.Default, new DateTime(2026, 1, 2)));

            var ids = (await ctx.GoalHistory.AsNoTracking().ToListAsync()).Select(x => x.Id).ToList();

            Assert.AreEqual(2, ids.Distinct().Count());
        }

        private sealed class Drink : Consumable
        {
            public Drink(Guid id, string name) : base(id, name, null, "") { }
            public override Nutrition GetNutrition(decimal grams) => new();
            public override decimal? DefaultAmountGrams => 250;
        }

        [TestMethod]
        public async Task Consumable_repository_not_found_and_duplicates()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFConsumableRepository(ctx);
            var apple = new Food(Guid.NewGuid(), "Apple", null, "", new Nutrition(52, 0.3m, 14, 0.2m, 10, 0, 2.4m));

            Assert.IsNull(await repo.Get(apple.Id));
            Assert.IsFalse(await repo.Update(apple));
            Assert.IsFalse(await repo.Delete(apple.Id));
            Assert.AreEqual(apple.Id, await repo.Add(apple));
            Assert.IsNull(await repo.Add(apple));
        }

        [TestMethod]
        public async Task Consumable_repository_cannot_store_unknown_consumable_types()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFConsumableRepository(ctx);

            Assert.IsNull(await repo.Add(new Drink(Guid.NewGuid(), "Water")));
        }

        [TestMethod]
        public async Task Updating_with_an_unknown_type_only_changes_the_common_fields()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFConsumableRepository(ctx);
            var apple = new Food(Guid.NewGuid(), "Apple", null, "", new Nutrition(52, 0.3m, 14, 0.2m, 10, 0, 2.4m), "123");
            await repo.Add(apple);

            Assert.IsTrue(await repo.Update(new Drink(apple.Id, "Apple juice")));

            var loaded = (Food)(await repo.Get(apple.Id))!;
            Assert.AreEqual("Apple juice", loaded.Name);
            Assert.AreEqual(52m, loaded.NutritionPer100g.Calories);
            Assert.AreEqual("123", loaded.Barcode);
        }

        [TestMethod]
        public async Task A_meal_updated_as_a_food_gets_nutrition()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFConsumableRepository(ctx);
            var meal = new Meal(Guid.NewGuid(), "Porridge", null, "");
            await repo.Add(meal);

            var asFood = new Food(meal.Id, "Porridge", null, "", new Nutrition(120, 4, 20, 2, 1, 0, 3), serving: new Serving("bowl", 250));
            Assert.IsTrue(await repo.Update(asFood));

            Assert.AreEqual(1, await ctx.Nutrition.CountAsync());
            var entity = await ctx.Consumables.AsNoTracking().Include(x => x.Nutrition).SingleAsync(x => x.Id == meal.Id);
            Assert.AreEqual(120m, entity.Nutrition!.Calories);
            Assert.AreEqual(250m, entity.ServingGrams);
        }

        [TestMethod]
        public async Task Consumable_repository_reports_database_failures()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFConsumableRepository(ctx);
            var apple = new Food(Guid.NewGuid(), "Apple", null, "", new Nutrition(52, 0.3m, 14, 0.2m, 10, 0, 2.4m));
            await repo.Add(apple);

            Broken(ctx);
            Assert.IsFalse(await repo.Update(apple));
            Assert.IsFalse(await repo.Delete(apple.Id));
        }
    }
}
