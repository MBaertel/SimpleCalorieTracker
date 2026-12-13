using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.HealthPlan.Agent;
using Domain.Health;
using Domain.Tracking;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class SessionAmountsTests
    {
        private static PlannedExercise Squat(decimal? kg = 40) =>
            new(Guid.NewGuid(), "Squat", new[] { DayOfWeek.Monday }) { Sets = 3, Reps = 10, WeightKg = kg, DurationMinutes = 9, EstimatedCalories = 90 };

        [TestMethod]
        public void Amounts_compare_with_the_plan()
        {
            var squat = Squat();
            Assert.AreEqual(0, new SessionResult().CompareTo(squat)); // nothing entered = as planned
            Assert.AreEqual(-1, new SessionResult(Reps: 8).CompareTo(squat));
            Assert.AreEqual(1, new SessionResult(WeightKg: 42.5m).CompareTo(squat));
            Assert.AreEqual(0.5m, new SessionResult(Sets: 3, Reps: 5).ShareOf(squat));
            // Without a planned weight, a weight added isn't "more".
            Assert.AreEqual(0, new SessionResult(WeightKg: 10).CompareTo(Squat(null)));

            var run = new PlannedExercise(Guid.NewGuid(), "Run", new[] { DayOfWeek.Monday }) { DurationMinutes = 30 };
            Assert.AreEqual(1, new SessionResult(Minutes: 40).CompareTo(run));
            Assert.AreEqual(new SessionResult(Minutes: 30), new SessionResult().Over(run));
        }

        [TestMethod]
        public async Task Logged_amounts_set_time_and_calories()
        {
            var app = new TestApp();
            var squat = Squat();
            await app.Plan.SaveAsync(squat);

            await app.Plan.LogSessionAsync(squat, TestApp.Now, SessionRating.Hard, new SessionResult(Sets: 2, Reps: 8));

            var entry = (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).OfType<ExcersizeEntry>().Single();
            Assert.AreEqual(new SessionResult(2, 8, 40), entry.Result); // the weight wasn't changed: as planned
            Assert.AreEqual(6, entry.DurationMinutes);
            Assert.AreEqual(60m, entry.CaloriesBurned);
            Assert.AreEqual(SessionRating.Hard, entry.Rating);
        }

        [TestMethod]
        public async Task Unrated_sessions_count_by_their_amounts_at_the_check_in()
        {
            var monday = new DateTime(2026, 12, 7, 9, 0, 0);
            var app = new TestApp(monday);
            await app.Tracking.AddWeightEntry(70);
            var profile = PlanProfiles.Female();
            profile.TrainingGoals = TrainingGoals.MuscleMass;
            profile.CheckInWeeks = 1;
            profile.IncludeWarmUp = profile.IncludeCoolDown = false;
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(profile));
            var plan = await app.Plan.GetPlanAsync();
            var more = plan.First(x => x.Reps != null);
            var asPlanned = plan.First(x => x.Reps != null && x.Id != more.Id);
            for (var day = monday.Date; day < monday.Date.AddDays(7); day = day.AddDays(1))
            {
                if (more.IsPlannedOn(day)) await app.Plan.LogSessionAsync(more, day, done: new SessionResult(Reps: more.Reps + 3));
                if (asPlanned.IsPlannedOn(day)) await app.Plan.LogSessionAsync(asPlanned, day, done: new SessionResult());
            }
            app.Clock.Advance(TimeSpan.FromDays(7));

            var checkIn = (await app.CheckIns.GetCheckInAsync())!;
            var moreItem = checkIn.Items.Single(x => x.Session.Id == more.Id);
            Assert.AreEqual(SessionRating.TooEasy, moreItem.SuggestedRating);
            Assert.IsTrue(moreItem.DidMore > 0);
            Assert.AreEqual(0, moreItem.FellShort);
            StringAssert.Contains(moreItem.LastDone, $"× {more.Reps + 3}");
            var plannedItem = checkIn.Items.Single(x => x.Session.Id == asPlanned.Id);
            Assert.AreEqual(SessionRating.JustRight, plannedItem.SuggestedRating);
            Assert.AreEqual(0, plannedItem.DidMore + plannedItem.FellShort);
        }

        [TestMethod]
        public async Task The_assistant_can_log_amounts_and_correct_them()
        {
            var app = new TestApp();
            var squat = Squat();
            squat.Days.Add(TestApp.Now.DayOfWeek);
            await app.Plan.SaveAsync(squat);

            var first = await app.Tools.RateSessionAsync(squat.Id, SessionRating.JustRight);
            Assert.IsNull(first.Done);
            var corrected = await app.Tools.RateSessionAsync(squat.Id, null, done: new SessionResult(Reps: 7));
            Assert.AreEqual(SessionRating.JustRight, corrected.Rating); // kept
            Assert.AreEqual(new SessionResult(3, 7, 40), corrected.Done);
            var entries = (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).OfType<ExcersizeEntry>().ToList();
            Assert.AreEqual(1, entries.Count);
            Assert.AreEqual(7, entries[0].Reps);
        }

        [TestMethod]
        public async Task The_assistant_can_add_stretches_and_posture_exercises()
        {
            var app = new TestApp();
            var stretch = await app.Tools.AddCustomExerciseAsync(new NewExercise("Couch stretch", ExerciseCategory.Mobility, MuscleGroups.None,
                Stretches: MobilityAreas.Hips, Minutes: 5));
            Assert.AreEqual(MobilityAreas.Hips, stretch.Stretches);
            var saved = (await app.Library.SearchAsync(text: "Couch stretch")).Single();
            Assert.IsTrue(ExercisePlanGenerator.IsStretch(saved));

            var posture = await app.Tools.AddCustomExerciseAsync(new NewExercise("Band pull-apart", ExerciseCategory.Strength, MuscleGroups.Back, IsPosture: true));
            Assert.IsTrue(posture.IsPosture);
        }
    }
}
