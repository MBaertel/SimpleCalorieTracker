using Domain.Foods;
using Domain.Tracking;
using Domain.Types;
using Presentation.ViewModels;

namespace Tests.Presentation
{
    [TestClass]
    public class HomeViewModelTests : UiTest
    {
        private static async Task SetGoals(UiApp app) =>
            await app.Backend.Goals.SaveGoalsAsync(new UserGoals
            {
                CaloriesPerDay = 2000, ProteinGrams = 150, CarbsGrams = 200, FatGrams = 70,
                StepsPerDay = 10000, ActiveMinutesPerDay = 30, ActiveMinutesPerWeek = 150,
            });

        [TestMethod]
        public async Task A_day_before_any_targets_shows_NA()
        {
            var app = new UiApp();
            var home = app.Get<HomeViewModel>();
            await home.ActivateAsync();
            Assert.AreEqual("Today", home.DayTitle);
            Assert.AreNotEqual("N/A", home.GoalText); // the defaults start today

            await home.PreviousDayCommand.RunAsync();
            Assert.AreEqual("N/A", home.RemainingText);
            Assert.AreEqual("no calorie target on this day", home.RemainingCaption);
            Assert.AreEqual("Budget N/A", home.BudgetText);
            Assert.AreEqual("N/A", home.GoalText);
            Assert.AreEqual(" / N/A g", home.Protein.Target);
            Assert.AreEqual(" / N/A g", home.Carbs.Target);
            Assert.AreEqual(" / N/A g", home.Fat.Target);
            Assert.AreEqual(0, home.Eaten);
            Assert.IsFalse(home.IsOverBudget);
            Assert.AreEqual("–", home.StepsText);
            Assert.AreEqual("Tap to enter steps", home.StepsGoalText);
            StringAssert.StartsWith(home.ActiveGoalText, "of N/A min · 0/");
            Assert.AreEqual("Nothing logged yet", home.LogSummary);
            Assert.IsTrue(home.ShowPlanSetup);
            Assert.IsFalse(home.HasSessions);
            Assert.AreEqual(string.Empty, home.PlanSummary);
            Assert.IsFalse(string.IsNullOrEmpty(home.PlanEmptyText));
            Assert.AreEqual($"All {Micronutrients.All.Count}", home.AllMicronutrientsText);

            await app.Backend.Tracking.SetSteps(app.Today.AddDays(-1), 4000);
            Assert.AreEqual("goal N/A", home.StepsGoalText); // refreshed by the event
        }

        [TestMethod]
        public async Task Targets_budget_and_the_log_follow_what_was_logged()
        {
            var app = new UiApp();
            await SetGoals(app);
            var home = app.Get<HomeViewModel>();
            await home.ActivateAsync();
            Assert.AreEqual("2,000", home.RemainingText);
            Assert.AreEqual("kcal remaining", home.RemainingCaption);
            Assert.AreEqual("Budget 2,000 kcal", home.BudgetText);
            Assert.AreEqual(" / 150 g", home.Protein.Target);

            var oats = new Food(Guid.NewGuid(), "Oats", null, "", new Nutrition(370, 13, 60, 7, 1, 0, 10,
                MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.Iron] = 4 })), serving: new Serving("cup", 80));
            await app.Backend.Consumables.Add(oats);
            await app.Backend.Tracking.AddIntakeEntry(oats, 160);
            await app.Backend.Tracking.AddIntakeEntry(1800, "Pizza");
            await app.Backend.Tracking.AddExerciseEntry("Run", 300, 30);
            await app.Backend.Tracking.AddWeightEntry(80.25m);
            var supplement = new Supplement(Guid.NewGuid(), "Iron", "capsule",
                MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.Iron] = 14 }));
            await app.Backend.Supplements.Add(supplement);
            await app.Backend.Tracking.AddSupplementEntry(supplement, 2);
            await app.Backend.Tracking.SetSteps(app.Today, 5000);
            await home.ActivateAsync();

            Assert.AreEqual(2392.0, home.Eaten, 0.5);
            Assert.AreEqual(2300.0, home.Budget, 0.5);
            Assert.IsTrue(home.IsOverBudget);
            Assert.AreEqual("kcal over budget", home.RemainingCaption);
            Assert.AreEqual("92", home.RemainingText);
            Assert.AreEqual("+300", home.BurnedText);
            Assert.AreEqual("5,000", home.StepsText);
            Assert.AreEqual("of 10,000 goal", home.StepsGoalText);
            Assert.AreEqual(0.5, home.StepsProgress, 0.001);
            Assert.AreEqual("30", home.ActiveText);
            Assert.AreEqual(1.0, home.ActiveProgress);
            StringAssert.StartsWith(home.ActiveGoalText, "of 30 min · 30/150 this week");
            Assert.IsTrue(home.HasMicronutrients);
            Assert.IsFalse(home.HasMacroNote); // the oats have macros

            var titles = home.Entries.Select(x => x.Title).ToList();
            CollectionAssert.AreEquivalent(new[] { "Oats", "Pizza", "Run", "Weight", "Iron" }, titles);
            Assert.IsTrue(home.Entries.Single(x => x.Title == "Oats").Subtitle.EndsWith("2 cups"));
            Assert.AreEqual("+300", home.Entries.Single(x => x.Title == "Run").ValueText);
            Assert.IsTrue(home.Entries.Single(x => x.Title == "Run").Subtitle.EndsWith("30 min"));
            Assert.AreEqual("80.3 kg", home.Entries.Single(x => x.Title == "Weight").ValueText);
            Assert.IsTrue(home.Entries.Single(x => x.Title == "Iron").Subtitle.EndsWith("2 capsule"));
            Assert.AreEqual("2 logged · 2,392 kcal", home.LogSummary);

            // A deleted food keeps the name it was shown with.
            await app.Backend.Consumables.Delete(oats.Id);
            await home.ActivateAsync();
            Assert.IsTrue(home.Entries.Any(x => x.Title == "Oats" && x.Subtitle.EndsWith("160 g")));

            // Deleting asks first.
            var pizza = home.Entries.Single(x => x.Title == "Pizza");
            await home.DeleteEntryCommand.RunAsync(pizza);
            Assert.AreEqual(5, home.Entries.Count);
            app.Dialogs.Confirms.Enqueue(true);
            await home.DeleteEntryCommand.RunAsync(pizza);
            await home.ActivateAsync();
            Assert.AreEqual(4, home.Entries.Count);
        }

        [TestMethod]
        public async Task Quick_kcal_alone_explains_the_empty_macros()
        {
            var app = new UiApp();
            var home = app.Get<HomeViewModel>();
            await app.Backend.Tracking.AddIntakeEntry(500);
            await home.ActivateAsync();
            Assert.IsTrue(home.HasMacroNote);
            Assert.AreEqual("Quick add", home.Entries.Single().Title);
        }

        [TestMethod]
        public async Task Days_can_be_browsed_back_but_not_into_the_future()
        {
            var app = new UiApp();
            await SetGoals(app);
            var home = app.Get<HomeViewModel>();
            await home.ActivateAsync();
            Assert.IsFalse(home.NextDayCommand.CanExecute(null));

            await home.PreviousDayCommand.RunAsync();
            Assert.AreEqual("Yesterday", home.DayTitle);
            Assert.AreEqual(app.Today.AddDays(-1), home.SelectedDate);
            Assert.IsTrue(home.NextDayCommand.CanExecute(null));
            // Targets only exist from the day they were first set.
            Assert.AreEqual("N/A", home.GoalText);
            Assert.IsFalse(string.IsNullOrEmpty(home.DateText));

            app.Dialogs.Numbers.Enqueue(7200.4m);
            await home.SetStepsCommand.RunAsync();
            Assert.AreEqual("7,200", home.StepsText);
            await home.SetStepsCommand.RunAsync(); // cancelled

            await home.ShowMicronutrientsCommand.RunAsync();
            StringAssert.StartsWith(app.Navigation.Pushed<MicronutrientsViewModel>().Subtitle, "Yesterday");

            await home.NextDayCommand.RunAsync();
            Assert.AreEqual("Today", home.DayTitle);
            Assert.AreEqual("2,000", home.GoalText);
        }

        [TestMethod]
        public async Task Planned_sessions_can_be_ticked_off()
        {
            var app = new UiApp();
            await app.Backend.Plan.SaveAsync(new PlannedExercise(Guid.NewGuid(), "Squat", Enum.GetValues<DayOfWeek>()) { Sets = 3, Reps = 10, EstimatedCalories = 120 });
            var home = app.Get<HomeViewModel>();
            await home.ActivateAsync();
            Assert.AreEqual("0 of 1 done", home.PlanSummary);

            await home.LogSessionCommand.RunAsync(home.Sessions[0]);
            await app.Navigation.Pushed<LogSessionViewModel>().SaveCommand.RunAsync();
            await home.ActivateAsync();
            Assert.AreEqual("1 of 1 done", home.PlanSummary);
            Assert.IsTrue(home.Sessions[0].IsDone);
            await home.LogSessionCommand.RunAsync(home.Sessions[0]); // already done
            Assert.AreEqual(1, home.Entries.Count(x => x.IsExercise));
        }

        [TestMethod]
        public async Task Buttons_open_the_sheet_and_the_plan_setup()
        {
            var app = new UiApp();
            var home = app.Get<HomeViewModel>();
            home.AddCommand.Execute(null);
            Assert.IsTrue(app.Get<MainViewModel>().IsAddSheetOpen);
            await home.SetUpPlanCommand.RunAsync();
            Assert.AreEqual(0, app.Navigation.Pushed<PlanSetupViewModel>().Step);
        }
    }
}
