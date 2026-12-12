using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.HealthPlan.Agent;
using Domain.Health;
using Domain.Tracking;

namespace Tests.Application.HealthPlan
{
    /// <summary>
    /// The survey: what the user wants (goals) and which parts of a plan get them there. Only the chosen parts are
    /// worked out and asked for; the rest is tracked without a target.
    /// </summary>
    [TestClass]
    public class PlanPartsTests
    {
        private static IEnumerable<string> Missing(HealthProfile profile, decimal? weight = null) =>
            PlanInputs.Check(profile, weight, TestApp.Now).Select(x => x.Field);

        [TestMethod]
        public void Each_part_asks_only_for_what_it_needs()
        {
            Assert.AreEqual(0, Missing(new HealthProfile { Parts = PlanParts.None }).Count());
            CollectionAssert.AreEqual(new[] { PlanInputs.CurrentWeightKg }, Missing(new HealthProfile { Parts = PlanParts.ExercisePlan }).ToArray());
            CollectionAssert.AreEqual(new[] { PlanInputs.ActivityLevel }, Missing(new HealthProfile { Parts = PlanParts.ActivityTargets }).ToArray());

            // A calorie target that keeps the weight needs no target weight.
            var keep = new HealthProfile { Parts = PlanParts.CalorieTarget, Goals = HealthGoals.StayHealthy };
            CollectionAssert.AreEqual(
                new[] { PlanInputs.Sex, PlanInputs.BirthDate, PlanInputs.HeightCm, PlanInputs.ActivityLevel, PlanInputs.CurrentWeightKg },
                Missing(keep).ToArray());

            // Losing weight does, and it has to be lower than now.
            var lose = PlanProfiles.Female();
            lose.Goals = HealthGoals.LoseWeight;
            Assert.AreEqual(0, Missing(lose, 70).Count());
            lose.TargetWeightKg = 75;
            Assert.AreEqual(PlanInputs.TargetWeightKg, Missing(lose, 70).Single());
            lose.Goals = HealthGoals.GainWeight;
            Assert.AreEqual(0, Missing(lose, 70).Count());
            lose.Goals = HealthGoals.LoseWeight | HealthGoals.GainWeight;
            Assert.AreEqual(PlanInputs.Goals, Missing(lose, 70).First());
        }

        [TestMethod]
        public async Task Just_tracking_proposes_no_targets()
        {
            var app = new TestApp();
            var profile = new HealthProfile { Goals = HealthGoals.StayHealthy, Parts = PlanParts.None };

            var proposal = await app.HealthPlan.PreviewAsync(profile);
            Assert.IsNull(proposal.Energy);
            Assert.IsNull(proposal.Macros);
            Assert.IsNull(proposal.WeightKg);
            Assert.IsNull(proposal.MacrosFor(2000));
            Assert.IsNull(proposal.WeeklyChangeAt(2000));
            Assert.AreEqual(0, proposal.Sessions.Count);
            Assert.AreEqual("trackingOnly", proposal.Notes.Single().Code);

            var goals = await app.HealthPlan.ApplyAsync(proposal);
            Assert.AreEqual(GoalTargets.All, goals.WithoutTarget);
            Assert.AreEqual(UserGoals.Default.CaloriesPerDay, goals.CaloriesPerDay); // kept for when a target is turned back on
            Assert.IsTrue(await app.HealthPlan.HasPlanAsync());

            var day = (await app.Goals.GetTargetAsync(TestApp.Now))!;
            Assert.IsNull(day.CalorieTarget);
            Assert.IsNull(day.ProteinGrams);
            Assert.IsNull(day.Steps);
            Assert.IsNull((await app.Summaries.GetWeekActivityAsync(TestApp.Now)).Goal);

            var progress = await app.HealthPlan.GetProgressAsync();
            Assert.IsTrue(progress.HasPlan);
            Assert.IsNull(progress.PlannedWeeklyChangeKg);
            Assert.IsNull(await app.HealthPlan.RecalculateAsync()); // nothing to recalculate
        }

        [TestMethod]
        public async Task An_exercise_plan_alone_leaves_calories_untargeted_and_follows_the_weight()
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(80);
            var profile = new HealthProfile { Goals = HealthGoals.ImproveFitness, Parts = PlanParts.ExercisePlan };
            profile.TrainingGoals = HealthProfile.TrainingFor(profile.Goals);

            var proposal = await app.HealthPlan.PreviewAsync(profile);
            Assert.IsNull(proposal.Energy);
            Assert.IsTrue(proposal.Sessions.Count > 0);
            var goals = await app.HealthPlan.ApplyAsync(proposal);
            Assert.AreEqual(GoalTargets.Calories | GoalTargets.Macros | GoalTargets.Activity, goals.WithoutTarget);

            // A weigh-in still updates the sessions' calorie estimates, and keeps the calories untargeted.
            var before = (await app.Plan.GetPlanAsync()).Where(x => x.IsGenerated && x.DurationMinutes != null).Sum(x => x.EstimatedCalories);
            await app.Tracking.AddWeightEntry(90);
            Assert.IsNotNull(await app.HealthPlan.RecalculateAsync());
            var after = (await app.Plan.GetPlanAsync()).Where(x => x.IsGenerated && x.DurationMinutes != null).Sum(x => x.EstimatedCalories);
            Assert.IsTrue(after > before);
            Assert.IsFalse((await app.Goals.GetGoalsAsync()).HasTarget(GoalTargets.Calories));
        }

        [TestMethod]
        public async Task An_own_calorie_target_without_the_calorie_part_gets_macros()
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(80);
            var proposal = await app.HealthPlan.PreviewAsync(new HealthProfile { Goals = HealthGoals.ImproveFitness, Parts = PlanParts.ExercisePlan });

            var goals = await app.HealthPlan.ApplyAsync(proposal, new PlanApplyOptions
            {
                Overrides = new Dictionary<GoalTargets, decimal> { [GoalTargets.Calories] = 2400 },
            });

            Assert.AreEqual(2400m, goals.TargetOrNull(GoalTargets.Calories));
            Assert.AreEqual(proposal.MacrosFor(2400)!.ProteinGrams, goals.TargetOrNull(GoalTargets.Protein));
            Assert.AreEqual(GoalTargets.Activity, goals.WithoutTarget);
        }

        [TestMethod]
        public async Task A_target_removed_by_hand_stays_off_until_handed_back()
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(70);
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(PlanProfiles.Female()));

            var goals = await app.Goals.RemoveTargetAsync(GoalTargets.Steps);
            Assert.IsFalse(goals.HasTarget(GoalTargets.Steps));
            Assert.IsTrue(goals.IsLocked(GoalTargets.Steps));

            await app.Tracking.AddWeightEntry(69); // recalculates
            Assert.IsFalse((await app.Goals.GetGoalsAsync()).HasTarget(GoalTargets.Steps));

            var back = await app.HealthPlan.SetLockAsync(GoalTargets.Steps, locked: false);
            Assert.IsTrue(back.HasTarget(GoalTargets.Steps));

            // Setting a value turns a target back on.
            await app.Goals.RemoveTargetAsync(GoalTargets.Calories);
            var own = await app.Goals.OverrideAsync(GoalTargets.Calories, 1900);
            Assert.AreEqual(1900m, own.TargetOrNull(GoalTargets.Calories));

            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Goals.RemoveTargetAsync(GoalTargets.None));
        }

        [TestMethod]
        public async Task Goals_without_a_calorie_target_may_have_no_calorie_number()
        {
            var app = new TestApp();
            var goals = UserGoals.Default;
            goals.CaloriesPerDay = 0;
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Goals.SaveGoalsAsync(goals));
            goals.WithoutTarget = GoalTargets.Calories;
            await app.Goals.SaveGoalsAsync(goals);
            Assert.AreEqual(GoalTargets.Calories, (await app.Goals.GetGoalsAsync()).WithoutTarget);
        }

        [TestMethod]
        public void Goals_suggest_parts_and_training()
        {
            Assert.AreEqual(PlanParts.CalorieTarget, HealthProfile.SuggestedParts(HealthGoals.LoseWeight));
            Assert.AreEqual(PlanParts.CalorieTarget | PlanParts.ExercisePlan, HealthProfile.SuggestedParts(HealthGoals.BuildMuscle));
            Assert.AreEqual(PlanParts.ExercisePlan | PlanParts.ActivityTargets, HealthProfile.SuggestedParts(HealthGoals.ImproveFitness));
            Assert.AreEqual(PlanParts.ActivityTargets, HealthProfile.SuggestedParts(HealthGoals.StayHealthy));
            Assert.AreEqual(PlanParts.None, HealthProfile.SuggestedParts(HealthGoals.None));

            Assert.AreEqual(TrainingGoals.MuscleMass, HealthProfile.TrainingFor(HealthGoals.GainWeight));
            Assert.AreEqual(TrainingGoals.Stamina | TrainingGoals.BodyComposition, HealthProfile.TrainingFor(HealthGoals.ImproveFitness | HealthGoals.LoseWeight));
            Assert.AreEqual(TrainingGoals.BodyComposition, HealthProfile.TrainingFor(HealthGoals.None));
        }

        [TestMethod]
        public void Keeping_the_weight_ignores_a_left_over_target_weight()
        {
            var profile = PlanProfiles.Female(); // target 62 kg
            Assert.AreEqual(GoalDirection.Lose, EnergyCalculator.Direction(profile, 70));

            profile.Goals = HealthGoals.StayHealthy;
            Assert.IsNull(profile.EffectiveTargetWeightKg(70));
            Assert.AreEqual(GoalDirection.Maintain, EnergyCalculator.Direction(profile, 70));

            // A body-fat goal then means a recomposition.
            profile.BodyFatPercent = 30;
            profile.TargetBodyFatPercent = 25;
            Assert.AreEqual(GoalDirection.Recomposition, EnergyCalculator.Direction(profile, 70));
        }

        [TestMethod]
        public async Task The_assistant_answers_the_survey()
        {
            var app = new TestApp();
            var result = await app.Tools.UpdateProfileAsync(new ProfileUpdate { Goals = HealthGoals.BuildMuscle, Parts = PlanParts.ExercisePlan });
            Assert.AreEqual(HealthGoals.BuildMuscle, result.Profile.Goals);
            Assert.AreEqual(TrainingGoals.MuscleMass, result.Profile.TrainingGoals);
            CollectionAssert.AreEqual(new[] { PlanInputs.CurrentWeightKg }, result.MissingInputs.Select(x => x.Field).ToArray());

            await app.Goals.SaveGoalsAsync(UserGoals.Default); // all targets on
            var removed = await app.Tools.RemoveTargetAsync(GoalTargets.Calories | GoalTargets.Macros);
            Assert.AreEqual(GoalTargets.Calories | GoalTargets.Macros, removed.Goals.WithoutTarget);
        }
    }
}
