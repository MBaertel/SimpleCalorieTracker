using Domain.Foods;
using Domain.Tracking;
using Domain.Types;

namespace Tests.Application
{
    [TestClass]
    public class DailySummaryServiceTests
    {
        private static Food Food(string name, decimal kcal, decimal protein, decimal salt, params (Micronutrient, decimal)[] micros) =>
            new(Guid.NewGuid(), name, null, "", new Nutrition(kcal, protein, 0, 0, 0, salt, 0,
                MicronutrientAmounts.From(micros.Select(x => new KeyValuePair<Micronutrient, decimal>(x.Item1, x.Item2)))));

        [TestMethod]
        public async Task Summarizes_macros_activity_and_steps()
        {
            var app = new TestApp();
            await app.Goals.SaveGoalsAsync(new UserGoals { CaloriesPerDay = 2000, ProteinGrams = 120, StepsPerDay = 8000, ActiveMinutesPerDay = 30, ActiveMinutesPerWeek = 150 });
            await app.Tracking.AddIntakeEntry(Food("Chicken", 165, 31, 0.2m), 200);
            await app.Tracking.AddIntakeEntry(150); // quick kcal, no macros
            await app.Tracking.AddExerciseEntry("Run", 300, 25);
            await app.Tracking.SetSteps(TestApp.Now, 6412);

            var summary = await app.Summaries.GetDailySummaryAsync(TestApp.Now);

            Assert.AreEqual(480, summary.CaloriesConsumed);
            Assert.AreEqual(62m, summary.Consumed.Protein);
            Assert.IsTrue(summary.HasMacroData);
            Assert.AreEqual(300m, summary.CaloriesBurned);
            Assert.AreEqual(25, summary.ActiveMinutes);
            Assert.AreEqual(6412, summary.Steps);
            Assert.AreEqual(2000, summary.CalorieTarget);
            Assert.AreEqual(120m, summary.Target.ProteinGrams);
        }

        [TestMethod]
        public async Task Micronutrients_report_coverage_and_derive_sodium_from_salt()
        {
            var app = new TestApp();
            // 300 kcal with iron data, 100 kcal without; the salt of both gives sodium.
            await app.Tracking.AddIntakeEntry(Food("Spinach pie", 300, 10, 1, (Micronutrient.Iron, 3)), 100);
            await app.Tracking.AddIntakeEntry(Food("Bread", 100, 3, 0.5m), 100);
            await app.Tracking.AddSupplementEntry(new Supplement(Guid.NewGuid(), "D3", "tablet",
                MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.VitaminD] = 20 })));

            var summary = await app.Summaries.GetDailySummaryAsync(TestApp.Now);
            var iron = summary.Micronutrients.Single(x => x.Info.Nutrient == Micronutrient.Iron);
            var sodium = summary.Micronutrients.Single(x => x.Info.Nutrient == Micronutrient.Sodium);
            var vitaminD = summary.Micronutrients.Single(x => x.Info.Nutrient == Micronutrient.VitaminD);
            var zinc = summary.Micronutrients.Single(x => x.Info.Nutrient == Micronutrient.Zinc);

            Assert.AreEqual(21, summary.Micronutrients.Count);
            Assert.AreEqual(3m, iron.Amount);
            Assert.AreEqual(0.75, iron.Coverage, 0.0001);
            Assert.AreEqual(600m, sodium.Amount);
            Assert.AreEqual(1.0, sodium.Coverage, 0.0001);
            Assert.IsFalse(sodium.IsOverLimit);
            Assert.AreEqual(20m, vitaminD.Amount);
            Assert.IsTrue(vitaminD.HasData);
            Assert.IsFalse(zinc.HasData);
        }

        [TestMethod]
        public async Task Range_returns_one_summary_per_day_and_week_activity()
        {
            var app = new TestApp();
            var monday = new DateTime(2026, 12, 7);
            await app.Tracking.AddExerciseEntry("Swim", 200, 40, day: monday);
            await app.Tracking.AddExerciseEntry("Walk", 100, 56, day: monday.AddDays(2));
            await app.Tracking.AddIntakeEntry(500, day: monday.AddDays(1));

            var days = await app.Summaries.GetDailySummariesAsync(monday, monday.AddDays(3));
            var week = await app.Summaries.GetWeekActivityAsync(monday.AddDays(3));

            Assert.AreEqual(4, days.Count);
            Assert.AreEqual(500, days[1].CaloriesConsumed);
            Assert.AreEqual(40, days[0].ActiveMinutes);
            Assert.IsNull(days[0].Steps);
            Assert.AreEqual(96, week.Minutes);
            Assert.AreEqual(150, week.Goal);
        }

        [TestMethod]
        public async Task Default_goals_apply_until_saved()
        {
            var app = new TestApp();
            Assert.AreEqual(UserGoals.Default.CaloriesPerDay, (await app.Goals.GetTargetAsync(TestApp.Now)).CalorieTarget);
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Goals.SaveGoalsAsync(new UserGoals { CaloriesPerDay = 0 }));
        }
    }
}
