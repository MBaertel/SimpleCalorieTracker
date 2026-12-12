using Domain.Tracking;

namespace Tests.Application
{
    [TestClass]
    public class GoalHistoryTests
    {
        private static UserGoals Kcal(decimal kcal)
        {
            var goals = UserGoals.Default;
            goals.CaloriesPerDay = kcal;
            return goals;
        }

        [TestMethod]
        public void A_day_gets_the_latest_targets_on_or_before_it()
        {
            var history = new GoalHistory(new[]
            {
                new GoalSnapshot(new DateTime(2026, 12, 8, 14, 0, 0), Kcal(1900)),
                new GoalSnapshot(new DateTime(2026, 12, 1), Kcal(2100)),
            });

            Assert.IsNull(history.ForDay(new DateTime(2026, 11, 30)));
            Assert.AreEqual(2100m, history.ForDay(new DateTime(2026, 12, 1))!.CalorieTarget);
            Assert.AreEqual(2100m, history.ForDay(new DateTime(2026, 12, 7, 23, 0, 0))!.CalorieTarget);
            Assert.AreEqual(1900m, history.ForDay(new DateTime(2026, 12, 8))!.CalorieTarget);
            Assert.AreEqual(1900m, history.ForDay(new DateTime(2027, 3, 1))!.CalorieTarget);
            Assert.AreEqual(new DateTime(2026, 12, 1), history.StartsOn);
            Assert.IsNull(GoalHistory.Empty.ForDay(DateTime.Today));
        }

        [TestMethod]
        public async Task Days_before_the_first_day_of_use_have_no_targets()
        {
            var app = new TestApp();
            await app.Tracking.AddIntakeEntry(500, day: TestApp.Now.AddDays(-3));

            var earlier = await app.Summaries.GetDailySummaryAsync(TestApp.Now.AddDays(-3));
            var today = await app.Summaries.GetDailySummaryAsync(TestApp.Now);
            var earlierWeek = await app.Summaries.GetWeekActivityAsync(TestApp.Now.AddDays(-7));

            Assert.IsFalse(earlier.HasTarget);
            Assert.IsNull(earlier.CalorieTarget);
            Assert.AreEqual(500, earlier.CaloriesConsumed);
            Assert.IsTrue(today.HasTarget); // listed from the first day of use, but without targets until some are set
            Assert.IsNull(today.CalorieTarget);
            Assert.IsNull(earlierWeek.Goal);
            Assert.IsNull(await app.Goals.GetTargetAsync(TestApp.Now.AddDays(-1)));
        }

        [TestMethod]
        public async Task Changing_goals_keeps_earlier_days_on_their_old_targets()
        {
            var app = new TestApp();
            var firstDay = TestApp.Now.Date;
            await app.Goals.SaveGoalsAsync(Kcal(2000));

            app.Clock.Advance(TimeSpan.FromDays(2));
            await app.Goals.OverrideAsync(GoalTargets.Calories, 1800);
            // A second change on the same day replaces that day's targets.
            await app.Goals.OverrideAsync(GoalTargets.Protein, 150);

            var days = await app.Summaries.GetDailySummariesAsync(firstDay.AddDays(-1), firstDay.AddDays(3));
            CollectionAssert.AreEqual(new int?[] { null, 2000, 2000, 1800, 1800 }, days.Select(x => x.CalorieTarget).ToList());
            Assert.AreEqual(UserGoals.Default.ProteinGrams, days[1].Target!.ProteinGrams);
            Assert.AreEqual(150m, days[3].Target!.ProteinGrams);
            Assert.AreEqual(2, (await app.Goals.GetHistoryAsync()).Snapshots.Count);
            Assert.AreEqual(1800m, (await app.Goals.GetGoalsAsync()).CaloriesPerDay);
        }

        [TestMethod]
        public async Task A_plan_recalculation_after_a_weigh_in_only_changes_targets_from_that_day()
        {
            var app = new TestApp(new DateTime(2026, 12, 1, 9, 0, 0));
            await app.Tracking.AddWeightEntry(72);
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(Tests.Application.HealthPlan.PlanProfiles.Female()));
            var planned = (await app.Goals.GetGoalsAsync()).CaloriesPerDay;

            app.Clock.Advance(TimeSpan.FromDays(5));
            await app.Tracking.AddWeightEntry(68);
            var recalculated = (await app.Goals.GetGoalsAsync()).CaloriesPerDay;

            Assert.AreNotEqual(planned, recalculated);
            Assert.AreEqual(planned, (await app.Goals.GetTargetAsync(new DateTime(2026, 12, 5)))!.CalorieTarget);
            Assert.AreEqual(recalculated, (await app.Goals.GetTargetAsync(new DateTime(2026, 12, 6)))!.CalorieTarget);
        }
    }
}
