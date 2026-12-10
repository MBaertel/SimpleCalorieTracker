using ApplicationLibrary.HealthPlan;
using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using ApplicationServices.EventRouting.Events.PlanEvents;
using ApplicationServices.EventRouting.Services;
using Domain.Health;
using Domain.Tracking;
using Infrastructure.Services.Queries.EF;
using Microsoft.EntityFrameworkCore;

namespace Tests.Application.HealthPlan
{
    /// <summary>Paths of <see cref="HealthPlanService"/> and <see cref="HealthPlanCoordinator"/> beyond the main flow.</summary>
    [TestClass]
    public class HealthPlanServiceEdgeTests
    {
        private static async Task<TestApp> WithPlanAsync(HealthProfile? profile = null, decimal weight = 70)
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(weight);
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(profile ?? PlanProfiles.Female()));
            return app;
        }

        [TestMethod]
        public async Task Without_a_clock_the_service_uses_the_system_time()
        {
            var app = new TestApp();
            var service = new HealthPlanService(app.HealthProfiles, app.Goals, app.Plan, new EFExerciseLibraryQueries(app.Db), app.TrackingQueries, app.Bus);

            Assert.AreEqual(0, (await service.GetMissingInputsAsync(PlanProfiles.Female(), 70)).Count);
        }

        [TestMethod]
        public async Task Previewing_an_incomplete_profile_throws_with_the_questions()
        {
            var app = new TestApp();

            var error = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => app.HealthPlan.PreviewAsync(new HealthProfile()));

            StringAssert.Contains(error.Message, "Which sex");
        }

        [TestMethod]
        [DataRow(ActivityLevel.Sedentary, 7000)]
        [DataRow(ActivityLevel.Light, 8000)]
        [DataRow(ActivityLevel.Active, 10000)]
        [DataRow(ActivityLevel.VeryActive, 11000)]
        public async Task Step_target_follows_the_activity_level(ActivityLevel level, int steps)
        {
            var app = new TestApp();
            var profile = PlanProfiles.Female();
            profile.ActivityLevel = level;

            // A weight passed in is used without any weigh-in being logged.
            var proposal = await app.HealthPlan.PreviewAsync(profile, 70);

            Assert.AreEqual(steps, proposal.StepsPerDay);
            Assert.AreEqual(70m, proposal.WeightKg);
        }

        [TestMethod]
        public async Task Without_sessions_the_activity_targets_fall_back_to_the_recommendation()
        {
            var app = new TestApp();
            var profile = PlanProfiles.Female();
            profile.SessionsPerWeek = 0;

            var proposal = await app.HealthPlan.PreviewAsync(profile, 70);

            Assert.AreEqual(30, proposal.ActiveMinutesPerDay);
            Assert.AreEqual(150, proposal.ActiveMinutesPerWeek);
            Assert.AreEqual(0, proposal.Sessions.Count);
        }

        [TestMethod]
        public async Task Deleting_the_only_weigh_in_leaves_the_targets_alone()
        {
            var app = await WithPlanAsync();
            var before = await app.Goals.GetGoalsAsync();
            var weighIn = (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).OfType<WeightEntry>().Single();

            Assert.IsTrue(await app.Tracking.DeleteEntry(weighIn));

            Assert.IsNull(await app.HealthPlan.RecalculateAsync());
            Assert.AreEqual(before.CaloriesPerDay, (await app.Goals.GetGoalsAsync()).CaloriesPerDay);
            Assert.IsNull(await app.HealthPlan.GetCurrentWeightAsync());
        }

        [TestMethod]
        public async Task An_incomplete_profile_is_not_recalculated_and_has_no_planned_rate()
        {
            var app = await WithPlanAsync();
            var profile = (await app.HealthPlan.GetProfileAsync())!;
            profile.HeightCm = null;
            await app.HealthPlan.SaveProfileAsync(profile);

            Assert.IsNull(await app.HealthPlan.RecalculateAsync());
            var progress = await app.HealthPlan.GetProgressAsync();
            Assert.IsTrue(progress.HasPlan);
            Assert.IsNull(progress.PlannedWeeklyChangeKg);
            Assert.IsNull(progress.EstimatedTargetDate);
        }

        [TestMethod]
        public async Task Only_the_last_four_weeks_count_for_the_trend()
        {
            var app = new TestApp();
            // A big drop long ago would look like fast loss if it were counted.
            await app.Tracking.AddWeightEntry(80, TestApp.Now.AddDays(-90));
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(PlanProfiles.Female()));
            var profile = (await app.HealthPlan.GetProfileAsync())!;
            profile.PlanStartedOn = TestApp.Now.Date.AddDays(-100);
            await app.HealthPlan.SaveProfileAsync(profile);

            foreach (var daysAgo in new[] { 21, 14, 7, 0 })
                await app.Tracking.AddWeightEntry(70, TestApp.Now.AddDays(-daysAgo));

            // Flat over the window while the plan expects a loss: eat less.
            Assert.AreEqual(-HealthPlanService.MaxAdjustmentStep, (await app.HealthPlan.GetProfileAsync())!.CalorieAdjustment);
            var progress = await app.HealthPlan.GetProgressAsync();
            Assert.AreEqual(0m, progress.ActualWeeklyChangeKg);
        }

        [TestMethod]
        public async Task Weight_changes_refresh_only_generated_library_sessions()
        {
            var app = await WithPlanAsync();
            var days = new[] { DayOfWeek.Sunday };
            var mine = new PlannedExercise(Guid.NewGuid(), "My ride", days) { ExerciseId = BuiltInExercises.Cycling, DurationMinutes = 60, EstimatedCalories = 1 };
            var noLibrary = new PlannedExercise(Guid.NewGuid(), "Generated, no link", days) { IsGenerated = true, DurationMinutes = 30, EstimatedCalories = 2 };
            var noDuration = new PlannedExercise(Guid.NewGuid(), "Generated, untimed", days) { IsGenerated = true, ExerciseId = BuiltInExercises.Cycling, EstimatedCalories = 3 };
            var unknown = new PlannedExercise(Guid.NewGuid(), "Generated, removed exercise", days) { IsGenerated = true, ExerciseId = Guid.NewGuid(), DurationMinutes = 30, EstimatedCalories = 4 };
            foreach (var s in new[] { mine, noLibrary, noDuration, unknown })
                await app.Plan.SaveAsync(s);
            var generated = (await app.Plan.GetPlanAsync()).First(x => x.IsGenerated && x.ExerciseId == BuiltInExercises.WarmUp);

            // Same weight: nothing to change.
            await app.Tracking.AddWeightEntry(70);
            Assert.AreEqual(generated.EstimatedCalories, (await app.Plan.GetPlanAsync()).Single(x => x.Id == generated.Id).EstimatedCalories);

            await app.Tracking.AddWeightEntry(80);

            var plan = (await app.Plan.GetPlanAsync()).ToDictionary(x => x.Id);
            Assert.AreEqual(ExercisePlanGenerator.EstimateCalories(3.5m, 80, generated.DurationMinutes!.Value), plan[generated.Id].EstimatedCalories);
            Assert.AreEqual(1m, plan[mine.Id].EstimatedCalories);
            Assert.AreEqual(2m, plan[noLibrary.Id].EstimatedCalories);
            Assert.AreEqual(3m, plan[noDuration.Id].EstimatedCalories);
            Assert.AreEqual(4m, plan[unknown.Id].EstimatedCalories);
        }

        [TestMethod]
        public async Task Locking_a_target_publishes_without_recalculating()
        {
            var app = await WithPlanAsync();
            var events = new List<GoalsChanged>();
            app.Bus.Subscribe<GoalsChanged>(e => { events.Add(e); return Task.CompletedTask; });

            var goals = await app.HealthPlan.SetLockAsync(GoalTargets.Steps, locked: true);

            Assert.IsTrue(goals.IsLocked(GoalTargets.Steps));
            Assert.IsTrue((await app.Goals.GetGoalsAsync()).IsLocked(GoalTargets.Steps));
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(ChangeSource.Manual, events[0].Source);
            Assert.AreSame(goals, events[0].Goals);
        }

        [TestMethod]
        public async Task Unlocking_without_a_plan_just_publishes()
        {
            var app = new TestApp();
            await app.Goals.OverrideAsync(GoalTargets.Calories, 2300);
            var events = new List<GoalsChanged>();
            app.Bus.Subscribe<GoalsChanged>(e => { events.Add(e); return Task.CompletedTask; });

            var goals = await app.HealthPlan.SetLockAsync(GoalTargets.Calories, locked: false, ChangeSource.Assistant);

            Assert.IsFalse(goals.IsLocked(GoalTargets.Calories));
            Assert.AreEqual(2300m, goals.CaloriesPerDay);
            Assert.AreEqual(ChangeSource.Assistant, events.Single().Source);
        }

        [TestMethod]
        public async Task Progress_without_profile_or_weight()
        {
            var app = new TestApp();

            var progress = await app.HealthPlan.GetProgressAsync();

            Assert.IsFalse(progress.HasPlan);
            Assert.IsNull(progress.CurrentWeightKg);
            Assert.IsNull(progress.TargetWeightKg);
            Assert.AreEqual(0, progress.SessionsPlanned);
            Assert.AreEqual(UserGoals.Default.CaloriesPerDay, progress.Goals.CaloriesPerDay);
            Assert.IsFalse(await app.HealthPlan.HasPlanAsync());
        }

        [TestMethod]
        public async Task Progress_with_a_profile_but_no_plan_shows_the_target()
        {
            var app = new TestApp();
            await app.HealthPlan.SaveProfileAsync(PlanProfiles.Female());
            await app.Tracking.AddWeightEntry(70);

            var progress = await app.HealthPlan.GetProgressAsync();

            Assert.IsFalse(progress.HasPlan);
            Assert.AreEqual(70m, progress.CurrentWeightKg);
            Assert.AreEqual(62m, progress.TargetWeightKg);
            Assert.IsNull(progress.PlannedWeeklyChangeKg);
        }

        [TestMethod]
        public async Task Saving_a_profile_fails_loudly_when_the_database_does_not_work()
        {
            var app = new TestApp();
            app.Db.Database.GetDbConnection().Close();

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => app.HealthPlan.SaveProfileAsync(PlanProfiles.Female()));
        }

        /// <summary>Counts recalculations; can be told to fail.</summary>
        private sealed class RecordingPlan : IHealthPlanService
        {
            public int Recalculations { get; private set; }
            public bool Fail { get; init; }

            public Task<PlanProposal?> RecalculateAsync(ChangeSource source = ChangeSource.Auto)
            {
                Recalculations++;
                return Fail ? throw new InvalidOperationException("boom") : Task.FromResult<PlanProposal?>(null);
            }

            public Task<HealthProfile?> GetProfileAsync() => throw new NotSupportedException();
            public Task SaveProfileAsync(HealthProfile profile) => throw new NotSupportedException();
            public Task<bool> HasPlanAsync() => throw new NotSupportedException();
            public Task<decimal?> GetCurrentWeightAsync() => throw new NotSupportedException();
            public Task<IReadOnlyList<MissingInput>> GetMissingInputsAsync(HealthProfile profile, decimal? weightKg = null) => throw new NotSupportedException();
            public Task<PlanProposal> PreviewAsync(HealthProfile profile, decimal? weightKg = null) => throw new NotSupportedException();
            public Task<UserGoals> ApplyAsync(PlanProposal proposal, PlanApplyOptions? options = null) => throw new NotSupportedException();
            public Task<UserGoals> SetLockAsync(GoalTargets targets, bool locked, ChangeSource source = ChangeSource.Manual) => throw new NotSupportedException();
            public Task<PlanProgress> GetProgressAsync() => throw new NotSupportedException();
        }

        [TestMethod]
        public async Task Coordinator_recalculates_on_weight_changes_only_and_subscribes_once()
        {
            var bus = new AsyncEventBus();
            var plan = new RecordingPlan();
            var coordinator = new HealthPlanCoordinator(bus, plan);
            coordinator.Start();
            coordinator.Start();

            var weight = new WeightEntry { WeightKg = 70 };
            await bus.PublishAsync(new WeightLogged(weight));
            Assert.AreEqual(1, plan.Recalculations);

            await bus.PublishAsync(new EntryDeleted(new StepsEntry { Steps = 100 }));
            Assert.AreEqual(1, plan.Recalculations);

            await bus.PublishAsync(new EntryDeleted(weight));
            Assert.AreEqual(2, plan.Recalculations);
        }

        [TestMethod]
        public async Task Coordinator_swallows_recalculation_errors()
        {
            var bus = new AsyncEventBus();
            var plan = new RecordingPlan { Fail = true };
            new HealthPlanCoordinator(bus, plan).Start();

            // Must not throw: logging a weight can't fail because the plan couldn't update.
            await bus.PublishAsync(new WeightLogged(new WeightEntry { WeightKg = 70 }));

            Assert.AreEqual(1, plan.Recalculations);
        }
    }
}
