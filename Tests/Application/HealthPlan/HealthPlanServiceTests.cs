using ApplicationLibrary.HealthPlan;
using ApplicationServices.EventRouting.Events.PlanEvents;
using Domain.Health;
using Domain.Tracking;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class HealthPlanServiceTests
    {
        private static async Task<(TestApp App, PlanProposal Proposal)> WithPlanAsync(decimal weight = 70)
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(weight);
            var proposal = await app.HealthPlan.PreviewAsync(PlanProfiles.Female());
            await app.HealthPlan.ApplyAsync(proposal);
            return (app, proposal);
        }

        [TestMethod]
        public async Task Missing_inputs_are_listed_in_asking_order()
        {
            var app = new TestApp();

            var missing = await app.HealthPlan.GetMissingInputsAsync(new HealthProfile());

            CollectionAssert.AreEqual(
                new[] { PlanInputs.Sex, PlanInputs.BirthDate, PlanInputs.HeightCm, PlanInputs.ActivityLevel, PlanInputs.CurrentWeightKg, PlanInputs.TargetWeightKg },
                missing.Select(x => x.Field).ToArray());
            Assert.IsTrue(missing.All(x => x.Question.EndsWith("?") || x.Question.EndsWith(".)")));
        }

        [TestMethod]
        public async Task Previewing_changes_nothing()
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(70);

            var proposal = await app.HealthPlan.PreviewAsync(PlanProfiles.Female());

            Assert.AreEqual(1770m, proposal.Energy!.TargetKcal);
            Assert.IsTrue(proposal.Sessions.Count > 0);
            Assert.IsNull(await app.HealthPlan.GetProfileAsync());
            Assert.AreEqual(UserGoals.Default.CaloriesPerDay, (await app.Goals.GetGoalsAsync()).CaloriesPerDay);
            Assert.AreEqual(0, (await app.Plan.GetPlanAsync()).Count);
        }

        [TestMethod]
        public async Task Applying_sets_targets_profile_and_sessions()
        {
            var (app, proposal) = await WithPlanAsync();

            var goals = await app.Goals.GetGoalsAsync();
            Assert.AreEqual(proposal.Energy!.TargetKcal, goals.CaloriesPerDay);
            Assert.AreEqual(proposal.Macros!.ProteinGrams, goals.ProteinGrams);
            Assert.AreEqual(proposal.StepsPerDay, goals.StepsPerDay);
            Assert.AreEqual(GoalTargets.None, goals.LockedTargets);
            Assert.AreEqual(TestApp.Now.Date, (await app.HealthPlan.GetProfileAsync())!.PlanStartedOn);
            Assert.IsTrue(await app.HealthPlan.HasPlanAsync());

            var plan = await app.Plan.GetPlanAsync();
            Assert.AreEqual(proposal.Sessions.Count, plan.Count);
            Assert.IsTrue(plan.All(x => x.IsGenerated && x.ExerciseId != null));
        }

        [TestMethod]
        public async Task Manual_targets_survive_applying_and_recalculating()
        {
            var (app, _) = await WithPlanAsync();
            await app.Goals.OverrideAsync(GoalTargets.Calories, 2500);

            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(PlanProfiles.Female()));
            await app.Tracking.AddWeightEntry(68);

            var goals = await app.Goals.GetGoalsAsync();
            Assert.AreEqual(2500m, goals.CaloriesPerDay);
            Assert.IsTrue(goals.IsLocked(GoalTargets.Calories));
            Assert.IsFalse(goals.IsLocked(GoalTargets.Protein));
        }

        [TestMethod]
        public async Task Overrides_when_applying_are_locked()
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(70);
            var proposal = await app.HealthPlan.PreviewAsync(PlanProfiles.Female());

            await app.HealthPlan.ApplyAsync(proposal, new PlanApplyOptions { Overrides = new Dictionary<GoalTargets, decimal> { [GoalTargets.Protein] = 150 } });

            var goals = await app.Goals.GetGoalsAsync();
            Assert.AreEqual(150m, goals.ProteinGrams);
            Assert.AreEqual(GoalTargets.Protein, goals.LockedTargets);
        }

        [TestMethod]
        public async Task Logging_weight_recalculates_the_targets()
        {
            var (app, proposal) = await WithPlanAsync();
            var events = new List<GoalsChanged>();
            app.Bus.Subscribe<GoalsChanged>(e => { events.Add(e); return Task.CompletedTask; });

            await app.Tracking.AddWeightEntry(66);

            var goals = await app.Goals.GetGoalsAsync();
            Assert.IsTrue(goals.CaloriesPerDay < proposal.Energy!.TargetKcal, "A lighter body needs less energy.");
            Assert.AreEqual(ChangeSource.Auto, events.Single().Source);
        }

        [TestMethod]
        public async Task Unlocking_hands_a_target_back_to_the_plan()
        {
            var (app, proposal) = await WithPlanAsync();
            await app.Goals.OverrideAsync(GoalTargets.Calories, 3000);

            var goals = await app.HealthPlan.SetLockAsync(GoalTargets.Calories, locked: false);

            Assert.AreEqual(proposal.Energy!.TargetKcal, goals.CaloriesPerDay);
            Assert.IsFalse(goals.IsLocked(GoalTargets.Calories));
        }

        [TestMethod]
        public async Task The_calorie_target_adapts_to_the_weight_trend_in_bounded_steps()
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(70, TestApp.Now.AddDays(-28));
            var proposal = await app.HealthPlan.PreviewAsync(PlanProfiles.Female());
            await app.HealthPlan.ApplyAsync(proposal);
            // Pretend the plan started four weeks ago.
            var profile = (await app.HealthPlan.GetProfileAsync())!;
            profile.PlanStartedOn = TestApp.Now.Date.AddDays(-28);
            await app.HealthPlan.SaveProfileAsync(profile);

            // The weight doesn't move although the plan expects −0.35 kg/week.
            foreach (var daysAgo in new[] { 21, 14, 7, 0 })
                await app.Tracking.AddWeightEntry(70, TestApp.Now.AddDays(-daysAgo));

            var adapted = (await app.HealthPlan.GetProfileAsync())!;
            Assert.AreEqual(-HealthPlanService.MaxAdjustmentStep, adapted.CalorieAdjustment);
            Assert.AreEqual(TestApp.Now.Date, adapted.LastAdjustedOn);
            // Only one step per week, however many weigh-ins.
            Assert.AreEqual(proposal.Energy!.TargetKcal - HealthPlanService.MaxAdjustmentStep, (await app.Goals.GetGoalsAsync()).CaloriesPerDay);
        }

        [TestMethod]
        public async Task Rebuilding_replaces_only_generated_sessions()
        {
            var (app, _) = await WithPlanAsync();
            var mine = new PlannedExercise(Guid.NewGuid(), "Climbing", new[] { DayOfWeek.Sunday }) { DurationMinutes = 90 };
            await app.Plan.SaveAsync(mine);

            var profile = PlanProfiles.Female();
            profile.TrainingGoals = TrainingGoals.Stamina;
            var proposal = await app.HealthPlan.PreviewAsync(profile);
            await app.HealthPlan.ApplyAsync(proposal);

            var plan = await app.Plan.GetPlanAsync();
            Assert.IsTrue(plan.Any(x => x.Id == mine.Id));
            Assert.AreEqual(proposal.Sessions.Count, plan.Count(x => x.IsGenerated));
            Assert.IsTrue(plan.Where(x => x.IsGenerated).All(x => proposal.Sessions.Any(s => s.Name == x.Name)));
        }

        [TestMethod]
        public async Task Planned_sessions_show_this_weeks_progression()
        {
            // The plan was applied on a Monday; three weeks later, steady progression has added three reps.
            var app = new TestApp(new DateTime(2026, 12, 7, 9, 0, 0));
            await app.Tracking.AddWeightEntry(70);
            var profile = PlanProfiles.Female();
            profile.Progression = ProgressionRate.Steady;
            profile.ProgressionMode = ProgressionMode.Schedule;
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(profile));
            var stored = (await app.Plan.GetPlanAsync()).First(x => x.Reps != null && x.IsPlannedOn(new DateTime(2026, 12, 28)));

            var sessions = await app.Plan.GetSessionsAsync(new DateTime(2026, 12, 28));

            var now = sessions.Single(x => x.Exercise.Id == stored.Id).Exercise;
            Assert.AreEqual(stored.Reps + 3, now.Reps);
            Assert.AreEqual(new DateTime(2026, 12, 7), stored.Progression!.StartsOn);
        }

        [TestMethod]
        public async Task Without_a_plan_weight_changes_leave_the_targets_alone()
        {
            var app = new TestApp();
            await app.Goals.OverrideAsync(GoalTargets.Calories, 2300);

            await app.Tracking.AddWeightEntry(70);

            Assert.AreEqual(2300m, (await app.Goals.GetGoalsAsync()).CaloriesPerDay);
            Assert.IsNull(await app.HealthPlan.RecalculateAsync());
        }

        [TestMethod]
        public async Task Progress_follows_a_hand_set_calorie_target_and_counts_sessions_from_the_plan_start()
        {
            var (app, proposal) = await WithPlanAsync();
            // 385 kcal more than planned: the deficit is gone.
            await app.Goals.OverrideAsync(GoalTargets.Calories, proposal.Energy!.TargetKcal + 385);

            var progress = await app.HealthPlan.GetProgressAsync();

            Assert.AreEqual(0m, progress.PlannedWeeklyChangeKg!.Value, 0.01m);
            Assert.IsNull(progress.EstimatedTargetDate);
            // The plan started today (a Thursday, not a training day), so nothing was due yet.
            Assert.AreEqual(0, progress.SessionsPlanned);
        }

        [TestMethod]
        public async Task Progress_compares_the_trend_with_the_plan()
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(71, TestApp.Now.AddDays(-14));
            await app.Tracking.AddWeightEntry(70.5m, TestApp.Now.AddDays(-7));
            await app.Tracking.AddWeightEntry(70, TestApp.Now);
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(PlanProfiles.Female()));

            var progress = await app.HealthPlan.GetProgressAsync();

            Assert.IsTrue(progress.HasPlan);
            Assert.AreEqual(70m, progress.CurrentWeightKg);
            Assert.AreEqual(62m, progress.TargetWeightKg);
            Assert.AreEqual(-0.35m, progress.PlannedWeeklyChangeKg);
            Assert.AreEqual(-0.5m, progress.ActualWeeklyChangeKg!.Value, 0.02m);
        }
    }
}
