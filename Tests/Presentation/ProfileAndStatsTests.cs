using Domain.Foods;
using Domain.Tracking;
using Domain.Types;
using Presentation.Charts;
using Presentation.Theming;
using Presentation.ViewModels;
using Tests.Application.HealthPlan;

namespace Tests.Presentation
{
    [TestClass]
    public class ProfileViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Themes_and_appearance_follow_the_theme_service()
        {
            var app = new UiApp();
            var profile = app.Get<ProfileViewModel>();
            await profile.ActivateAsync();

            Assert.AreEqual(2, profile.Themes.Count);
            Assert.IsTrue(profile.Themes[0].IsSelected);
            Assert.AreEqual("#1E7A4F", profile.Themes[0].Accent);
            Assert.AreEqual("Fresh", profile.Themes[0].Name);
            Assert.IsFalse(string.IsNullOrEmpty(profile.Themes[0].Background + profile.Themes[0].Surface));

            profile.SelectThemeCommand.Execute(profile.Themes[1]);
            Assert.AreEqual("plum", app.Themes.CurrentThemeId);
            Assert.IsTrue(profile.Themes.Single(x => x.Id == "plum").IsSelected);

            profile.AppearanceIndex = 2;
            Assert.AreEqual(AppearanceMode.Dark, app.Themes.Appearance);
            profile.AppearanceIndex = -1; // nothing selected
            profile.AppearanceIndex = 2; // unchanged
            Assert.AreEqual(2, profile.AppearanceIndex);
            Assert.AreEqual(3, profile.AppearanceOptions.Count);
        }

        [TestMethod]
        public async Task Without_a_plan_goals_are_edited_directly()
        {
            var app = new UiApp();
            var profile = app.Get<ProfileViewModel>();
            await profile.ActivateAsync();
            Assert.IsFalse(profile.HasHealthPlan);
            Assert.AreEqual("Set up my plan", profile.PlanButtonText);
            Assert.IsFalse(profile.HasPlanProgress);
            Assert.IsTrue(profile.Goals.All(x => !x.IsManual));

            var calories = profile.Goals.Single(x => x.Target == GoalTargets.Calories);
            await profile.EditGoalCommand.RunAsync(calories); // choice cancelled
            app.Dialogs.Choices.Enqueue("Set my own value");
            await profile.EditGoalCommand.RunAsync(calories); // number cancelled
            app.Dialogs.Choices.Enqueue("Set my own value");
            app.Dialogs.Numbers.Enqueue(1850.6m);
            await profile.EditGoalCommand.RunAsync(calories);

            Assert.AreEqual("1,851 kcal", profile.Goals.Single(x => x.Target == GoalTargets.Calories).ValueText);
            var goals = await app.Backend.Goals.GetGoalsAsync();
            Assert.AreEqual(1851m, goals.CaloriesPerDay);
            Assert.IsFalse(goals.IsLocked(GoalTargets.Calories));

            // Calories can be counted without a target, and given one again.
            app.Dialogs.Choices.Enqueue("Track without a target");
            await profile.EditGoalCommand.RunAsync(profile.Goals.Single(x => x.Target == GoalTargets.Calories));
            Assert.AreEqual("No target", profile.Goals.Single(x => x.Target == GoalTargets.Calories).ValueText);
            Assert.IsFalse((await app.Backend.Goals.GetGoalsAsync()).HasTarget(GoalTargets.Calories));
            Assert.IsNull((await app.Backend.Summaries.GetDailySummaryAsync(app.Today)).CalorieTarget);
            app.Dialogs.Choices.Enqueue("Set my own value");
            app.Dialogs.Numbers.Enqueue(2000);
            await profile.EditGoalCommand.RunAsync(profile.Goals.Single(x => x.Target == GoalTargets.Calories));
            Assert.AreEqual("2,000 kcal", profile.Goals.Single(x => x.Target == GoalTargets.Calories).ValueText);

            await profile.SetUpPlanCommand.RunAsync();
            app.Navigation.Pushed<PlanSetupViewModel>();
        }

        [TestMethod]
        public async Task With_a_plan_edits_become_manual_and_can_be_handed_back()
        {
            var app = new UiApp();
            await app.Backend.Tracking.AddWeightEntry(70);
            await app.Backend.HealthPlan.ApplyAsync(await app.Backend.HealthPlan.PreviewAsync(PlanProfiles.Female()));
            var profile = app.Get<ProfileViewModel>();
            await profile.ActivateAsync();

            Assert.IsTrue(profile.HasHealthPlan);
            Assert.AreEqual("Rebuild plan", profile.PlanButtonText);
            StringAssert.Contains(profile.PlanSummary, "kg less a week");
            StringAssert.StartsWith(profile.PlanDetail, "70 kg → 62 kg · there around ");
            Assert.IsFalse(profile.HasPlanProgress); // no trend yet, and no session due on a Thursday (Mon/Wed/Fri plan)
            Assert.IsTrue(profile.HasPlan);
            Assert.IsTrue(profile.Plan.Any(x => x.IsGenerated));

            var protein = profile.Goals.Single(x => x.Target == GoalTargets.Protein);
            app.Dialogs.Choices.Enqueue("Set my own value");
            app.Dialogs.Numbers.Enqueue(140);
            await profile.EditGoalCommand.RunAsync(protein);
            protein = profile.Goals.Single(x => x.Target == GoalTargets.Protein);
            Assert.IsTrue(protein.IsManual);
            Assert.AreEqual("140 g", protein.ValueText);

            await profile.EditGoalCommand.RunAsync(protein); // choice cancelled
            app.Dialogs.Choices.Enqueue("Set my own value");
            app.Dialogs.Numbers.Enqueue(145);
            await profile.EditGoalCommand.RunAsync(protein);
            protein = profile.Goals.Single(x => x.Target == GoalTargets.Protein);
            Assert.AreEqual("145 g", protein.ValueText);

            app.Dialogs.Choices.Enqueue("Let the plan set it");
            await profile.EditGoalCommand.RunAsync(protein);
            protein = profile.Goals.Single(x => x.Target == GoalTargets.Protein);
            Assert.IsFalse(protein.IsManual);
            Assert.AreNotEqual("145 g", protein.ValueText);

            // Plan sessions open in the editor.
            await profile.OpenPlannedCommand.RunAsync(profile.Plan[0]);
            Assert.AreEqual("Edit exercise", app.Navigation.Pushed<PlannedExerciseEditorViewModel>().Title);
            await profile.AddPlannedCommand.RunAsync();
            Assert.AreEqual("Plan exercise", app.Navigation.Pushed<PlannedExerciseEditorViewModel>().Title);

            // A weigh-in recalculates the targets, and the profile reloads.
            await app.Backend.Tracking.AddWeightEntry(69);
            StringAssert.StartsWith(profile.PlanDetail, "69 kg");
        }

        [TestMethod]
        public async Task Plan_progress_shows_the_measured_trend()
        {
            var start = UiApp.DefaultNow.AddDays(-28);
            var app = new UiApp(start);
            await app.Backend.Tracking.AddWeightEntry(72);
            var gaining = PlanProfiles.Female();
            gaining.TargetWeightKg = 75;
            await app.Backend.HealthPlan.ApplyAsync(await app.Backend.HealthPlan.PreviewAsync(gaining));
            for (var day = 7; day <= 28; day += 7)
                await app.Backend.Tracking.AddWeightEntry(72 + day / 14m, start.AddDays(day));
            app.Backend.Clock.Advance(TimeSpan.FromDays(28));

            var profile = app.Get<ProfileViewModel>();
            await profile.ActivateAsync();
            StringAssert.Contains(profile.PlanSummary, "kg more a week");
            StringAssert.StartsWith(profile.PlanProgress, "Last 4 weeks: +0.5 kg a week");
            StringAssert.Contains(profile.PlanProgress, "sessions done");
        }
    }

    [TestClass]
    public class StatsViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Empty_history_shows_dashes()
        {
            var app = new UiApp();
            var stats = app.Get<StatsViewModel>();
            await stats.ActivateAsync();
            Assert.IsFalse(stats.HasWeight);
            Assert.AreEqual("–", stats.WeightText);
            Assert.IsNull(stats.WeightValues);
            Assert.IsFalse(stats.HasIntake);
            Assert.AreEqual("–", stats.AverageIntakeText);
            Assert.IsFalse(stats.HasProjection);
            Assert.AreEqual("Goals reached · last 30 days", stats.GoalsTitle);
            Assert.AreEqual(" of 0 days", stats.CalorieGoal.Target);
            Assert.AreEqual(30, stats.IntakeBars!.Count);
        }

        [TestMethod]
        public async Task Days_are_judged_against_their_own_targets()
        {
            // Goals set ten days ago; nothing before that has a target.
            var start = UiApp.DefaultNow.AddDays(-10);
            var app = new UiApp(start);
            await app.Backend.Goals.SaveGoalsAsync(new UserGoals { CaloriesPerDay = 2000, ProteinGrams = 100, CarbsGrams = 200, FatGrams = 60, StepsPerDay = 8000, ActiveMinutesPerDay = 30, ActiveMinutesPerWeek = 150 });
            app.Backend.Clock.Advance(TimeSpan.FromDays(10));
            var food = new Food(Guid.NewGuid(), "Rice", null, "", new Nutrition(100, 10, 20, 0, 0, 0, 0));
            await app.Backend.Consumables.Add(food);

            await app.Backend.Tracking.AddIntakeEntry(2500, day: app.Today.AddDays(-12)); // before any target
            await app.Backend.Tracking.AddIntakeEntry(food, 1500, day: app.Today.AddDays(-3)); // 1,500 kcal, 150 g protein
            await app.Backend.Tracking.AddIntakeEntry(2600, day: app.Today.AddDays(-2));       // over
            await app.Backend.Tracking.AddIntakeEntry(900);                                         // today: pending
            await app.Backend.Tracking.SetSteps(app.Today.AddDays(-3), 9000);
            await app.Backend.Tracking.SetSteps(app.Today.AddDays(-2), 3000);
            for (var day = 20; day >= 0; day -= 5)
                await app.Backend.Tracking.AddWeightEntry(80 - (20 - day) * 0.1m, app.Today.AddDays(-day).AddHours(8));

            var stats = app.Get<StatsViewModel>();
            await stats.ActivateAsync();

            Assert.AreEqual("1", stats.CalorieGoal.Value);
            Assert.AreEqual(" of 2 days", stats.CalorieGoal.Target);
            Assert.AreEqual("1", stats.ProteinGoal.Value);
            Assert.AreEqual(" of 1 days", stats.ProteinGoal.Target);
            Assert.AreEqual("1", stats.StepsGoal.Value);
            Assert.AreEqual(" of 2 days", stats.StepsGoal.Target);
            Assert.AreEqual(" of 0 sessions", stats.ExerciseGoal.Target);

            var bars = stats.IntakeBars!;
            Assert.AreEqual(BarState.Pending, bars[^13].State); // no target yet
            Assert.AreEqual(BarState.WithinTarget, bars[^4].State);
            Assert.AreEqual(BarState.OverTarget, bars[^3].State);
            Assert.AreEqual(BarState.Pending, bars[^1].State); // today
            Assert.AreEqual(2000, stats.IntakeTarget);
            Assert.AreEqual("Target 2,000", stats.TargetLegend);
            Assert.AreEqual("1,875", stats.AverageIntakeText);

            Assert.IsTrue(stats.HasWeight);
            Assert.AreEqual("78.0", stats.WeightText);
            Assert.AreEqual("−2.0 kg", stats.WeightDeltaText);
            Assert.AreEqual("Today", stats.WeightEndLabel);
            Assert.AreEqual(5, stats.WeightValues!.Count);
            StringAssert.StartsWith(stats.ProjectionText, "Projected 75.0 kg");

            stats.SelectedPeriod = 0;
            await stats.ActivateAsync();
            Assert.AreEqual("Goals reached · last 7 days", stats.GoalsTitle);
            Assert.AreEqual(7, stats.IntakeBars!.Count);
            Assert.AreEqual(2, stats.WeightValues!.Count);
            Assert.IsFalse(stats.HasProjection); // too few weigh-ins

            stats.SelectedPeriod = 2;
            await stats.ActivateAsync();
            Assert.AreEqual("Goals reached · last 12 months", stats.GoalsTitle);
            Assert.AreEqual(12, stats.IntakeBars!.Count);
            Assert.AreEqual(BarState.Pending, stats.IntakeBars[^1].State); // this month isn't over
            Assert.AreEqual(3, stats.Periods.Count);
        }

        [TestMethod]
        public async Task A_year_view_judges_finished_months()
        {
            var now = UiApp.DefaultNow;
            var start = new DateTime(now.Year, now.Month, 1).AddMonths(-2).AddHours(12);
            var app = new UiApp(start);
            await app.Backend.Goals.SaveGoalsAsync(new UserGoals { CaloriesPerDay = 2000, ProteinGrams = 100, CarbsGrams = 200, FatGrams = 60, StepsPerDay = 8000, ActiveMinutesPerDay = 30, ActiveMinutesPerWeek = 150 });
            app.Backend.Clock.Advance(now - start);
            await app.Backend.Tracking.AddIntakeEntry(2500, day: start.AddDays(3));
            await app.Backend.Tracking.AddIntakeEntry(1500, day: start.AddMonths(1).AddDays(3));
            await app.Backend.Tracking.AddWeightEntry(80, app.Today.AddDays(-40));

            var stats = app.Get<StatsViewModel>();
            stats.SelectedPeriod = 2;
            await stats.ActivateAsync();

            var bars = stats.IntakeBars!;
            Assert.AreEqual(BarState.OverTarget, bars[^3].State);
            Assert.AreEqual(BarState.WithinTarget, bars[^2].State);
            Assert.AreEqual(BarState.Pending, bars[^4].State); // before the goals
            Assert.AreNotEqual("Today", stats.WeightEndLabel);
        }
    }
}
