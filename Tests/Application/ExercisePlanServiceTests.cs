using Domain.Tracking;

namespace Tests.Application
{
    [TestClass]
    public class ExercisePlanServiceTests
    {
        [TestMethod]
        public async Task Sessions_are_done_once_logged_from_the_plan()
        {
            var app = new TestApp(); // Thursday 10 Dec 2026
            var cycling = new PlannedExercise(Guid.NewGuid(), "Cycling, moderate", new[] { DayOfWeek.Thursday }) { DurationMinutes = 30, EstimatedCalories = 245 };
            var squats = new PlannedExercise(Guid.NewGuid(), "Squats", new[] { DayOfWeek.Thursday, DayOfWeek.Monday }) { Sets = 3, Reps = 10, WeightKg = 60 };
            await app.Plan.SaveAsync(cycling);
            await app.Plan.SaveAsync(squats);

            await app.Plan.LogSessionAsync(cycling, TestApp.Now);
            var sessions = await app.Plan.GetSessionsAsync(TestApp.Now);

            Assert.AreEqual(2, sessions.Count);
            Assert.IsTrue(sessions.Single(x => x.Exercise.Id == cycling.Id).IsDone);
            Assert.IsFalse(sessions.Single(x => x.Exercise.Id == squats.Id).IsDone);

            var summary = await app.Summaries.GetDailySummaryAsync(TestApp.Now);
            Assert.AreEqual(245m, summary.CaloriesBurned);
            Assert.AreEqual(30, summary.ActiveMinutes);
        }

        [TestMethod]
        public async Task Adherence_counts_planned_days_up_to_today()
        {
            var app = new TestApp();
            var monday = new DateTime(2026, 12, 7);
            var run = new PlannedExercise(Guid.NewGuid(), "Run", new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday });
            await app.Plan.SaveAsync(run);
            await app.Plan.LogSessionAsync(run, monday);

            // Mon and Wed are past; Fri 11 Dec is in the future and doesn't count yet.
            var adherence = await app.Plan.GetAdherenceAsync(monday, monday.AddDays(6));

            Assert.AreEqual(new ApplicationLibrary.ExercisePlan.PlanAdherence(1, 2), adherence);
        }

        [TestMethod]
        public async Task Plan_can_be_edited_and_deleted()
        {
            var app = new TestApp();
            var plank = new PlannedExercise(Guid.NewGuid(), "Plank", new[] { DayOfWeek.Sunday }) { DurationMinutes = 5 };
            await app.Plan.SaveAsync(plank);

            plank.Days.Add(DayOfWeek.Saturday);
            plank.DurationMinutes = 6;
            await app.Plan.SaveAsync(plank);
            var saved = (await app.Plan.GetPlanAsync()).Single();
            Assert.AreEqual(2, saved.Days.Count);
            Assert.AreEqual(6, saved.DurationMinutes);

            await app.Plan.DeleteAsync(plank.Id);
            Assert.AreEqual(0, (await app.Plan.GetPlanAsync()).Count);
            await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
                app.Plan.SaveAsync(new PlannedExercise(Guid.NewGuid(), "Never", Array.Empty<DayOfWeek>())));
        }
    }
}
