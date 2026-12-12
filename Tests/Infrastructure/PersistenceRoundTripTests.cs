using Domain.Foods;
using Domain.Health;
using Domain.Tracking;
using Domain.Types;
using Tests.Application;
using Tests.Data;

namespace Tests.Infrastructure
{
    [TestClass]
    public class PersistenceRoundTripTests
    {
        [TestMethod]
        public async Task Meal_keeps_cooked_weight_portions_and_ingredients()
        {
            var app = new TestApp();
            var rice = ConsumableData.CreateFood("Rice", 360);
            var meal = new Meal(Guid.NewGuid(), "Risotto", null, "", new[] { new Ingredient(rice, 300) }, cookedWeightGrams: 900, portions: 3);
            await app.Consumables.Add(meal);

            var loaded = (Meal)(await app.Consumables.Get(meal.Id))!;
            Assert.AreEqual(900m, loaded.CookedWeightGrams);
            Assert.AreEqual(3, loaded.Portions);
            Assert.AreEqual(120m, loaded.NutritionPer100g.Calories, 0.0001m);

            loaded.Ingredients.Add(new Ingredient(ConsumableData.CreateFood("Parmesan", 400), 50));
            loaded.CookedWeightGrams = null;
            Assert.IsTrue(await app.Consumables.Update(loaded));

            var updated = (Meal)(await app.Consumables.Get(meal.Id))!;
            Assert.AreEqual(2, updated.Ingredients.Count);
            Assert.IsNull(updated.CookedWeightGrams);
            Assert.AreEqual(350m, updated.TotalWeightGrams);
        }

        [TestMethod]
        public async Task Food_keeps_serving_barcode_and_micronutrients()
        {
            var app = new TestApp();
            var food = new Food(Guid.NewGuid(), "Rye bread", "Bakery", "",
                new Nutrition(228, 6, 45, 1.5m, 3, 1.2m, 7,
                    MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.Iron] = 2.1m, [Micronutrient.Folate] = 30 })),
                "4001", new Serving("slice", 45));
            await app.Consumables.Add(food);

            var loaded = (Food)(await app.Consumables.Get(food.Id))!;
            var summary = await app.ConsumableQueries.FindByBarcode("4001");

            Assert.AreEqual(new Serving("slice", 45), loaded.Serving);
            Assert.AreEqual(2.1m, loaded.NutritionPer100g.Micronutrients.Get(Micronutrient.Iron));
            Assert.AreEqual(30m, loaded.NutritionPer100g.Micronutrients.Get(Micronutrient.Folate));
            Assert.AreEqual(food.Id, summary!.Id);
            Assert.AreEqual(45m, summary.Serving!.Grams);
            Assert.IsNull(await app.ConsumableQueries.FindByBarcode("nope"));
        }

        [TestMethod]
        public async Task Food_used_in_a_meal_cannot_be_deleted()
        {
            var app = new TestApp();
            var meal = ConsumableData.CreateMeal();
            await app.Consumables.Add(meal);

            Assert.IsFalse(await app.Consumables.Delete(meal.Ingredients[0].Consumable.Id));
            Assert.IsTrue(await app.Consumables.Delete(meal.Id));
            Assert.IsTrue(await app.Consumables.Delete(meal.Ingredients[0].Consumable.Id));
        }

        [TestMethod]
        public async Task Supplements_round_trip()
        {
            var app = new TestApp();
            var magnesium = new Supplement(Guid.NewGuid(), "Magnesium citrate", "capsule",
                MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.Magnesium] = 150 }));

            Assert.IsTrue(await app.Supplements.Add(magnesium));
            magnesium.DoseLabel = "2 capsules";
            Assert.IsTrue(await app.Supplements.Update(magnesium));

            var all = await app.SupplementQueries.GetAll();
            Assert.AreEqual("2 capsules", all.Single().DoseLabel);
            Assert.AreEqual(150m, all.Single().PerDose.Get(Micronutrient.Magnesium));
            Assert.IsTrue(await app.Supplements.Delete(magnesium.Id));
            Assert.IsNull(await app.Supplements.Get(magnesium.Id));
        }

        [TestMethod]
        public async Task Goals_are_saved_as_a_single_row()
        {
            var app = new TestApp();
            var goals = UserGoals.Default;
            goals.ProteinGrams = 160;
            await app.Goals.SaveGoalsAsync(goals);
            goals.StepsPerDay = 10000;
            await app.Goals.SaveGoalsAsync(goals);

            var loaded = await app.Goals.GetGoalsAsync();
            Assert.AreEqual(160m, loaded.ProteinGrams);
            Assert.AreEqual(10000, loaded.StepsPerDay);
            Assert.AreEqual(1, app.Db.Goals.Count());
        }
            [TestMethod]
        public async Task Health_profile_keeps_every_field()
        {
            var app = new TestApp();
            var profile = new HealthProfile
            {
                Sex = Sex.Male, BirthDate = new DateTime(1990, 2, 3), HeightCm = 182.5m, ActivityLevel = ActivityLevel.Active,
                BodyFatPercent = 21.5m, TargetWeightKg = 78, TargetBodyFatPercent = 15, Rate = ChangeRate.Slow,
                TrainingGoals = TrainingGoals.MuscleMass | TrainingGoals.Stamina, FocusAreas = MuscleGroups.Legs | MuscleGroups.Core,
                SessionsPerWeek = 5, MinutesPerSession = 50, PreferredDays = new() { DayOfWeek.Sunday, DayOfWeek.Wednesday },
                PlanStartedOn = new DateTime(2026, 11, 1), CalorieAdjustment = -120, LastAdjustedOn = new DateTime(2026, 12, 1),
                Experience = ExperienceLevel.Advanced, Equipment = Equipment.Dumbbells | Equipment.PullUpBar,
                Limitations = Limitations.Knees | Limitations.HighImpact, ExcludedExerciseIds = new() { BuiltInExercises.Squat, BuiltInExercises.Running },
                Style = SessionStyle.Intense, IncludeWarmUp = false, IncludeCoolDown = true, Progression = ProgressionRate.Ambitious,
                WeeklyChangeKg = 0.35m, MeasuredBmrKcal = 1820, MaintenanceKcal = 2650.5m,
                Goals = HealthGoals.LoseWeight | HealthGoals.ImproveFitness, Parts = PlanParts.CalorieTarget | PlanParts.ActivityTargets,
            };
            Assert.IsTrue(await app.HealthProfiles.Save(profile));
            profile.Rate = ChangeRate.Fast;
            Assert.IsTrue(await app.HealthProfiles.Save(profile));

            var loaded = (await app.HealthProfiles.Get())!;
            Assert.AreEqual(Sex.Male, loaded.Sex);
            Assert.AreEqual(new DateTime(1990, 2, 3), loaded.BirthDate);
            Assert.AreEqual(182.5m, loaded.HeightCm);
            Assert.AreEqual(ActivityLevel.Active, loaded.ActivityLevel);
            Assert.AreEqual(21.5m, loaded.BodyFatPercent);
            Assert.AreEqual(78m, loaded.TargetWeightKg);
            Assert.AreEqual(15m, loaded.TargetBodyFatPercent);
            Assert.AreEqual(ChangeRate.Fast, loaded.Rate);
            Assert.AreEqual(TrainingGoals.MuscleMass | TrainingGoals.Stamina, loaded.TrainingGoals);
            Assert.AreEqual(MuscleGroups.Legs | MuscleGroups.Core, loaded.FocusAreas);
            Assert.AreEqual(5, loaded.SessionsPerWeek);
            Assert.AreEqual(50, loaded.MinutesPerSession);
            CollectionAssert.AreEquivalent(new[] { DayOfWeek.Sunday, DayOfWeek.Wednesday }, loaded.PreferredDays);
            Assert.AreEqual(new DateTime(2026, 11, 1), loaded.PlanStartedOn);
            Assert.AreEqual(-120m, loaded.CalorieAdjustment);
            Assert.AreEqual(new DateTime(2026, 12, 1), loaded.LastAdjustedOn);
            Assert.AreEqual(ExperienceLevel.Advanced, loaded.Experience);
            Assert.AreEqual(Equipment.Dumbbells | Equipment.PullUpBar, loaded.Equipment);
            Assert.AreEqual(Limitations.Knees | Limitations.HighImpact, loaded.Limitations);
            CollectionAssert.AreEquivalent(new[] { BuiltInExercises.Squat, BuiltInExercises.Running }, loaded.ExcludedExerciseIds);
            Assert.AreEqual(SessionStyle.Intense, loaded.Style);
            Assert.IsFalse(loaded.IncludeWarmUp);
            Assert.IsTrue(loaded.IncludeCoolDown);
            Assert.AreEqual(ProgressionRate.Ambitious, loaded.Progression);
            Assert.AreEqual(0.35m, loaded.WeeklyChangeKg);
            Assert.AreEqual(1820m, loaded.MeasuredBmrKcal);
            Assert.AreEqual(2650.5m, loaded.MaintenanceKcal);
            Assert.AreEqual(HealthGoals.LoseWeight | HealthGoals.ImproveFitness, loaded.Goals);
            Assert.AreEqual(PlanParts.CalorieTarget | PlanParts.ActivityTargets, loaded.Parts);
            Assert.AreEqual(1, app.Db.HealthProfiles.Count());
        }

        [TestMethod]
        public async Task Exercise_library_is_seeded_and_built_ins_cannot_be_deleted()
        {
            var app = new TestApp();

            var all = await app.Library.GetAllAsync();
            Assert.AreEqual(BuiltInExercises.Create().Count, all.Count);
            Assert.AreEqual("Squat", all[0].Name);
            Assert.IsTrue(all.All(x => x.IsBuiltIn));
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => app.Library.DeleteAsync(BuiltInExercises.Squat));

            var mine = new ExerciseDefinition(Guid.NewGuid(), "Sled push", ExerciseCategory.Strength, MuscleGroups.Legs, 6) { DefaultSets = 4 };
            await app.Library.SaveAsync(mine);
            mine.Name = "Prowler push";
            await app.Library.SaveAsync(mine);
            var loaded = (await app.Library.GetAsync(mine.Id))!;
            Assert.AreEqual("Prowler push", loaded.Name);
            Assert.AreEqual(4, loaded.DefaultSets);
            Assert.AreEqual(mine.Id, (await app.Library.GetAllAsync())[^1].Id);

            await app.Library.DeleteAsync(mine.Id);
            Assert.IsNull(await app.Library.GetAsync(mine.Id));
        }

        [TestMethod]
        public async Task Goal_locks_and_plan_links_are_kept()
        {
            var app = new TestApp();
            var goals = UserGoals.Default;
            goals.LockedTargets = GoalTargets.Calories | GoalTargets.Steps;
            goals.WithoutTarget = GoalTargets.Steps | GoalTargets.Fat;
            await app.Goals.SaveGoalsAsync(goals);
            var progression = new Progression(new DateTime(2026, 12, 7), 1, 10, 14, 4, 60, 2.5m);
            var session = new PlannedExercise(Guid.NewGuid(), "Squat", new[] { DayOfWeek.Monday }) { ExerciseId = BuiltInExercises.Squat, IsGenerated = true, Progression = progression };
            await app.Plan.SaveAsync(session);

            Assert.AreEqual(GoalTargets.Calories | GoalTargets.Steps, (await app.Goals.GetGoalsAsync()).LockedTargets);
            Assert.AreEqual(GoalTargets.Steps | GoalTargets.Fat, (await app.Goals.GetGoalsAsync()).WithoutTarget);
            Assert.AreEqual(GoalTargets.Steps | GoalTargets.Fat, (await app.Goals.GetHistoryAsync()).Snapshots.Last().Goals.WithoutTarget);
            var loaded = (await app.Plan.GetPlanAsync()).Single();
            Assert.AreEqual(BuiltInExercises.Squat, loaded.ExerciseId);
            Assert.IsTrue(loaded.IsGenerated);
            Assert.AreEqual(progression, loaded.Progression);

            var running = (await app.Library.GetAsync(BuiltInExercises.Running))!;
            Assert.AreEqual(Limitations.Knees | Limitations.HighImpact, running.Stresses);
            Assert.AreEqual(Equipment.Pool, (await app.Library.SearchAsync(text: "Swimming")).Single().Equipment);
            Assert.IsTrue((await app.Library.SearchAsync(text: "HIIT")).Single().IsIntervals);
        }

        [TestMethod]
        public async Task Goal_history_keeps_one_snapshot_per_day()
        {
            var app = new Tests.Application.TestApp();
            var repository = new global::Infrastructure.Services.Repositories.EF.EFGoalRepository(app.Db);
            var day = new DateTime(2026, 12, 12);
            var goals = UserGoals.Default;

            goals.CaloriesPerDay = 1900;
            Assert.IsTrue(await repository.Save(goals, day.AddHours(8)));
            goals.CaloriesPerDay = 1850;
            Assert.IsTrue(await repository.Save(goals, day.AddHours(20)));

            var history = await repository.GetHistory();
            Assert.AreEqual(2, history.Count); // the startup snapshot plus one for the 12th
            Assert.AreEqual(day, history[^1].EffectiveFrom);
            Assert.AreEqual(1850m, history[^1].Goals.CaloriesPerDay);
            Assert.AreEqual(1850m, (await repository.Get())!.CaloriesPerDay);
        }
    }
}
