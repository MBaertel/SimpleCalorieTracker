using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Goals;
using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.TrackingService;
using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using ApplicationServices.EventRouting.Types;
using ApplicationServices.Utils;
using Domain.Foods;
using Domain.Health;
using Domain.Tracking;
using Domain.Types;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;
using Microsoft.EntityFrameworkCore;
using Tests.Data;

namespace Tests.Application
{
    /// <summary>Argument checks, failure paths and defaults of the application services.</summary>
    [TestClass]
    public class ServiceGuardTests
    {
        /// <summary>Makes every following database command fail (see RepositoryEdgeCaseTests).</summary>
        private static void BreakDatabase(TestApp app) => app.Db.Database.GetDbConnection().Close();

        /// <summary>Reads still work but inserts into <paramref name="table"/> fail, like a full or read-only disk.</summary>
        private static void RejectInserts(TestApp app, string table) =>
#pragma warning disable EF1003 // The table name is a constant from the test, and SQL can't take identifiers as parameters.
            app.Db.Database.ExecuteSqlRaw("CREATE TRIGGER reject_" + table + " BEFORE INSERT ON \"" + table + "\" BEGIN SELECT RAISE(ABORT, 'read-only'); END;");
#pragma warning restore EF1003

        // ---- Goals

        [TestMethod]
        public async Task Goal_service_works_without_a_clock_or_event_bus()
        {
            var app = new TestApp();
            var goals = new GoalService(new EFGoalRepository(app.Db));

            var result = await goals.OverrideAsync(GoalTargets.Steps, 12000);

            Assert.AreEqual(12000, result.StepsPerDay);
            Assert.IsTrue(result.IsLocked(GoalTargets.Steps));
            Assert.IsNotNull(await goals.GetTargetAsync(DateTime.Now));
        }

        [TestMethod]
        [DataRow(GoalTargets.Protein)]
        [DataRow(GoalTargets.Carbs)]
        [DataRow(GoalTargets.Fat)]
        [DataRow(GoalTargets.Steps)]
        [DataRow(GoalTargets.ActiveMinutesPerDay)]
        [DataRow(GoalTargets.ActiveMinutesPerWeek)]
        public async Task Negative_goals_are_rejected(GoalTargets target)
        {
            var app = new TestApp();
            var goals = UserGoals.Default;
            goals.Set(target, -1);

            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Goals.SaveGoalsAsync(goals));
            Assert.AreEqual(UserGoals.Default.Get(target), (await app.Goals.GetGoalsAsync()).Get(target));
        }

        [TestMethod]
        [DataRow(GoalTargets.None)]
        [DataRow(GoalTargets.Calories | GoalTargets.Fat)]
        public async Task Overriding_needs_a_single_target(GoalTargets target)
        {
            var app = new TestApp();
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Goals.OverrideAsync(target, 100));
        }

        [TestMethod]
        public async Task Goals_that_cannot_be_stored_raise_an_error()
        {
            var app = new TestApp();
            BreakDatabase(app);
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => app.Goals.SaveGoalsAsync(UserGoals.Default));
        }

        // ---- Tracking

        [TestMethod]
        public async Task Tracking_service_validates_its_inputs()
        {
            var app = new TestApp();
            var food = ConsumableData.CreateFood();
            var supplement = new Supplement(Guid.NewGuid(), "Iron", "tablet");

            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Tracking.AddIntakeEntry(food, 0));
            await Assert.ThrowsExceptionAsync<ArgumentException>(() => app.Tracking.AddExerciseEntry(" ", 100));
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Tracking.AddExerciseEntry("Run", -1));
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Tracking.AddExerciseEntry("Run", 100, durationMinutes: 0));
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Tracking.AddWeightEntry(701));
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Tracking.AddSupplementEntry(supplement, 0));
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Tracking.SetSteps(TestApp.Now, -1));
            Assert.AreEqual(0, (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).Count());
        }

        [TestMethod]
        public async Task Exercise_without_duration_and_entries_on_other_days()
        {
            var app = new TestApp();

            var run = await app.Tracking.AddExerciseEntry("  Run ", 300);
            var yesterday = await app.Tracking.AddIntakeEntry(500, "late snack", TestApp.Now.AddDays(-1));
            var today = await app.Tracking.AddIntakeEntry(200, day: TestApp.Now.Date);

            Assert.AreEqual("Run", run.Name);
            Assert.IsNull(run.DurationMinutes);
            // Another day is logged at noon; today keeps the current time.
            Assert.AreEqual(TestApp.Now.Date.AddDays(-1).AddHours(12), yesterday.Timestamp);
            Assert.AreEqual(TestApp.Now, today.Timestamp);
        }

        [TestMethod]
        public async Task Tracking_reports_entries_that_cannot_be_stored_or_deleted()
        {
            var app = new TestApp();
            var service = new DefaultTrackingService(app.TrackingRepository, app.TrackingQueries, app.Bus);

            Assert.IsFalse(await service.DeleteEntry(new WeightEntry { WeightKg = 70 }));
            // No clock: the system time is used.
            var now = (await service.AddWeightEntry(70)).Timestamp;
            Assert.IsTrue(Math.Abs((now - DateTime.Now).TotalMinutes) < 5);

            BreakDatabase(app);
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => service.AddIntakeEntry(100));
        }

        [TestMethod]
        public async Task Logging_publishes_the_entry()
        {
            var app = new TestApp();
            var received = new List<TimeSeriesEntry>();
            Task Record(TimeSeriesEntry e) { received.Add(e); return Task.CompletedTask; }
            app.Bus.Subscribe<IntakeLogged>(e => Record(e.Entry));
            app.Bus.Subscribe<ExcersizeLogged>(e => Record(e.Entry));
            app.Bus.Subscribe<WeightLogged>(e => Record(e.Entry));
            app.Bus.Subscribe<StepsLogged>(e => Record(e.Entry));
            app.Bus.Subscribe<SupplementLogged>(e => Record(e.Entry));
            app.Bus.Subscribe<EntryDeleted>(e => Record(e.Entry));

            var intake = await app.Tracking.AddIntakeEntry(250);
            var exercise = await app.Tracking.AddExerciseEntry("Walk", 120, 30);
            var weight = await app.Tracking.AddWeightEntry(72);
            var steps = await app.Tracking.SetSteps(TestApp.Now, 8000);
            var supplement = await app.Tracking.AddSupplementEntry(new Supplement(Guid.NewGuid(), "D3", "drop"));
            await app.Tracking.DeleteEntry(intake);

            CollectionAssert.AreEqual(new TimeSeriesEntry[] { intake, exercise, weight, steps, supplement, intake }, received);
        }

        // ---- Exercise plan

        [TestMethod]
        public async Task Exercise_plan_without_a_clock_and_failure_paths()
        {
            var app = new TestApp();
            var service = new ExercisePlanService(new EFExercisePlanRepository(app.Db), new EFExercisePlanQueries(app.Db), app.TrackingQueries, app.Tracking);

            Assert.AreEqual(0, (await service.GetSessionsAsync(TestApp.Now)).Count);
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => service.DeleteAsync(Guid.NewGuid()));
            // A range that ends before it starts has nothing planned.
            Assert.AreEqual(new PlanAdherence(0, 0), await service.GetAdherenceAsync(TestApp.Now, TestApp.Now.AddDays(-1)));

            RejectInserts(app, "PlannedExercises");
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
                service.SaveAsync(new PlannedExercise(Guid.NewGuid(), "Bike", new[] { DayOfWeek.Monday })));
        }

        [TestMethod]
        public async Task Adherence_stops_at_today_and_untimed_sessions_log_zero_calories()
        {
            var app = new TestApp(); // Thursday 2026-12-10
            var stretch = new PlannedExercise(Guid.NewGuid(), "Stretch", Enum.GetValues<DayOfWeek>());
            await app.Plan.SaveAsync(stretch);
            await app.Plan.LogSessionAsync(stretch, TestApp.Now);

            // Asking about the next ten days counts only today.
            var adherence = await app.Plan.GetAdherenceAsync(TestApp.Now, TestApp.Now.AddDays(10));

            Assert.AreEqual(new PlanAdherence(1, 1), adherence);
            var logged = (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).OfType<ExcersizeEntry>().Single();
            Assert.AreEqual(0m, logged.CaloriesBurned);
            Assert.IsNull(logged.DurationMinutes);
            Assert.IsTrue((await app.Plan.GetSessionsAsync(TestApp.Now)).Single().IsDone);
        }

        // ---- Exercise library

        [TestMethod]
        public async Task Library_protects_built_ins_and_requires_muscle_groups()
        {
            var app = new TestApp();
            var squat = (await app.Library.GetAsync(BuiltInExercises.Squat))!;

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => app.Library.SaveAsync(squat));
            await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
                app.Library.SaveAsync(new ExerciseDefinition(Guid.NewGuid(), "Nothing", ExerciseCategory.Mobility, MuscleGroups.None, 2)));
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => app.Library.DeleteAsync(BuiltInExercises.Squat));
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => app.Library.SetFavouriteAsync(Guid.NewGuid(), true));
        }

        [TestMethod]
        public async Task Library_updates_existing_custom_exercises_and_reports_failures()
        {
            var app = new TestApp();
            var sled = new ExerciseDefinition(Guid.NewGuid(), "Sled push", ExerciseCategory.Strength, MuscleGroups.Legs, 6);
            await app.Library.SaveAsync(sled);

            sled.Met = 7;
            await app.Library.SaveAsync(sled);
            Assert.AreEqual(7m, (await app.Library.GetAsync(sled.Id))!.Met);
            Assert.AreEqual(1, (await app.Library.GetAllAsync()).Count(x => x.Id == sled.Id));

            await app.Library.DeleteAsync(sled.Id);
            Assert.IsNull(await app.Library.GetAsync(sled.Id));

            RejectInserts(app, "ExerciseLibrary");
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
                app.Library.SaveAsync(new ExerciseDefinition(Guid.NewGuid(), "Rope", ExerciseCategory.Cardio, MuscleGroups.Arms, 8)));
        }

        // ---- Food lookup

        [TestMethod]
        public async Task Food_lookup_names_its_source_and_ignores_empty_barcodes()
        {
            var app = new TestApp();

            Assert.AreEqual("Fake DB", app.Lookup.OnlineSourceName);
            Assert.IsNull(await app.Lookup.FindByBarcodeAsync(null!));
            Assert.IsNull(await app.Lookup.FindByBarcodeAsync("no digits"));
            Assert.AreEqual(0, app.Online.BarcodeLookups);
        }

        [TestMethod]
        public async Task Importing_a_food_that_cannot_be_saved_fails()
        {
            var app = new TestApp();
            var food = ConsumableData.CreateFood("Oat drink");
            BreakDatabase(app);

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => app.Lookup.ImportAsync(food));
        }

        // ---- Daily summary and trend

        [TestMethod]
        public async Task Summary_range_must_not_end_before_it_starts()
        {
            var app = new TestApp();
            await Assert.ThrowsExceptionAsync<ArgumentException>(() => app.Summaries.GetDailySummariesAsync(TestApp.Now, TestApp.Now.AddDays(-1)));
        }

        [TestMethod]
        public async Task Supplements_alone_fully_cover_their_nutrients()
        {
            var app = new TestApp();
            await app.Tracking.AddSupplementEntry(new Supplement(Guid.NewGuid(), "D3", "drop",
                MicronutrientAmounts.Empty.With(Micronutrient.VitaminD, 20)));

            var summary = await app.Summaries.GetDailySummaryAsync(TestApp.Now);

            var vitaminD = summary.Micronutrients.Single(x => x.Info.Nutrient == Micronutrient.VitaminD);
            var iron = summary.Micronutrients.Single(x => x.Info.Nutrient == Micronutrient.Iron);
            Assert.AreEqual(1.0, vitaminD.Coverage);
            Assert.IsTrue(vitaminD.HasData);
            Assert.AreEqual(0.0, iron.Coverage);
            Assert.IsFalse(iron.HasData);
        }

        [TestMethod]
        public void Micronutrient_status_progress_and_limits()
        {
            var sodium = Micronutrients.Get(Micronutrient.Sodium);

            var over = new MicronutrientStatus(sodium, 2500, 0);
            Assert.IsTrue(over.HasData);
            Assert.IsTrue(over.IsOverLimit);
            Assert.AreEqual(1.25, over.Progress, 1e-9);
            Assert.IsFalse(new MicronutrientStatus(sodium, 2000, 1).IsOverLimit);
            Assert.IsFalse(new MicronutrientStatus(Micronutrients.Get(Micronutrient.Iron), 50, 1).IsOverLimit);

            var noReference = new MicronutrientStatus(sodium with { ReferenceAmount = 0 }, 10, 1);
            Assert.AreEqual(0, noReference.Progress);
        }

        [TestMethod]
        public void Net_calories_subtract_the_burned_ones()
        {
            var summary = new ApplicationServices.DailySummary.DailySummary
            {
                Consumed = new Nutrition(2000.4m, 0, 0, 0, 0, 0, 0),
                CaloriesBurned = 499.6m,
            };

            Assert.AreEqual(1500, summary.NetCalories);
            Assert.IsNull(summary.CalorieTarget);
            Assert.IsFalse(summary.HasTarget);
        }

        [TestMethod]
        public void Trend_needs_spread_in_time_and_predicts_along_the_line()
        {
            var day = new DateTime(2026, 1, 1);
            // Same instant: no spread at all, even when no minimum span is required.
            Assert.IsNull(Trend.Fit(new[] { (day, 70m), (day, 71m), (day, 72m) }, minSpanDays: 0));

            var fit = Trend.Fit(new[] { (day, 70m), (day.AddDays(7), 69m), (day.AddDays(14), 68m) })!;
            Assert.AreEqual(-1.0 / 7, fit.SlopePerDay, 1e-9);
            Assert.AreEqual(67.0, fit.ValueAt(day.AddDays(21)), 1e-9);
        }
    }
}
