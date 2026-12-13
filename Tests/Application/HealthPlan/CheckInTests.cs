using ApplicationLibrary.HealthPlan;
using Domain.Health;
using Domain.Tracking;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class CheckInTests
    {
        /// <summary>A Monday: the plan starts on it, so sessions fall on Mon/Wed/Fri.</summary>
        private static readonly DateTime Monday = new(2026, 12, 7, 9, 0, 0);

        private static async Task<TestApp> WithPlanAsync(Action<HealthProfile>? change = null)
        {
            var app = new TestApp(Monday);
            await app.Tracking.AddWeightEntry(70);
            var profile = PlanProfiles.Female();
            profile.TrainingGoals = TrainingGoals.MuscleMass;
            profile.CheckInWeeks = 1;
            profile.IncludeWarmUp = profile.IncludeCoolDown = false;
            change?.Invoke(profile);
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(profile));
            return app;
        }

        private static async Task<PlannedExercise> SessionAsync(TestApp app, string name) =>
            (await app.Plan.GetPlanAsync()).Single(x => x.Name == name);

        /// <summary>Logs every session of the week as done, rated <paramref name="rating"/>.</summary>
        private static async Task LogWeekAsync(TestApp app, PlannedExercise session, SessionRating? rating)
        {
            for (var day = Monday.Date; day < Monday.Date.AddDays(7); day = day.AddDays(1))
                if (session.IsPlannedOn(day)) await app.Plan.LogSessionAsync(session, day, rating);
        }

        [TestMethod]
        public async Task A_new_plan_progresses_by_feedback_and_waits_for_the_check_in()
        {
            var app = await WithPlanAsync();
            var plan = await app.Plan.GetPlanAsync();
            Assert.IsTrue(plan.All(x => x.Progression is { ByFeedback: true, Level: 0 }));

            // Weeks pass, but without a check-in nothing gets harder.
            var squat = plan.First(x => x.Reps != null);
            Assert.AreEqual(squat.Reps, squat.AsOf(Monday.AddDays(21)).Reps);

            Assert.IsNull(await app.CheckIns.GetCheckInAsync());
            app.Clock.Advance(TimeSpan.FromDays(6));
            Assert.IsNull(await app.CheckIns.GetCheckInAsync());
            app.Clock.Advance(TimeSpan.FromDays(1));
            var checkIn = await app.CheckIns.GetCheckInAsync();
            Assert.IsNotNull(checkIn);
            Assert.IsTrue(checkIn.IsDue);
            Assert.AreEqual(Monday.Date, checkIn.From);
            Assert.AreEqual(plan.Count, checkIn.Items.Count);
        }

        [TestMethod]
        public async Task Ratings_set_the_next_level()
        {
            var app = await WithPlanAsync();
            var plan = (await app.Plan.GetPlanAsync()).Where(x => x.Reps != null).Take(4).ToList();
            await LogWeekAsync(app, plan[0], SessionRating.TooEasy);
            await LogWeekAsync(app, plan[1], SessionRating.JustRight);
            await LogWeekAsync(app, plan[2], SessionRating.Hard);
            await LogWeekAsync(app, plan[3], null);
            app.Clock.Advance(TimeSpan.FromDays(7));

            var checkIn = (await app.CheckIns.GetCheckInAsync())!;
            var items = plan.Select(p => checkIn.Items.Single(x => x.Session.Id == p.Id)).ToList();
            Assert.AreEqual(SessionRating.TooEasy, items[0].SuggestedRating);
            Assert.AreEqual(SessionRating.Hard, items[2].SuggestedRating);
            // Done every time but never rated: just right.
            Assert.AreEqual(SessionRating.JustRight, items[3].SuggestedRating);
            Assert.AreEqual(items[0].Planned, items[0].Done);
            Assert.IsTrue(items[0].Ratings.All(x => x == SessionRating.TooEasy));

            var result = await app.CheckIns.ApplyAsync(items.Select(x => new CheckInAnswer(x.Session.Id, x.SuggestedRating)).ToList());

            var after = await app.Plan.GetPlanAsync();
            int Level(PlannedExercise p) => after.Single(x => x.Id == p.Id).Progression!.Level;
            Assert.AreEqual(2, Level(plan[0]));
            Assert.AreEqual(1, Level(plan[1]));
            Assert.AreEqual(0, Level(plan[2]));
            Assert.AreEqual(1, Level(plan[3]));
            var today = app.Clock.GetLocalNow().Date;
            Assert.AreEqual(plan[0].Reps + 2, after.Single(x => x.Id == plan[0].Id).AsOf(today).Reps);
            StringAssert.StartsWith(result.Changes.First(x => x.StartsWith(plan[0].Name)), $"{plan[0].Name}: harder, now ");
            Assert.IsTrue(result.Changes.Contains($"{plan[2].Name}: stays the same"));

            // The next period starts now.
            Assert.AreEqual(today, (await app.HealthPlan.GetProfileAsync())!.LastCheckInOn);
            Assert.IsNull(await app.CheckIns.GetCheckInAsync());
        }

        [TestMethod]
        public async Task Not_finishing_steps_back_but_never_below_the_start()
        {
            var app = await WithPlanAsync();
            var session = (await app.Plan.GetPlanAsync()).First(x => x.Reps != null);
            session.Progression = session.Progression! with { Level = 1 };
            await app.Plan.SaveAsync(session);
            app.Clock.Advance(TimeSpan.FromDays(14));

            await app.CheckIns.ApplyAsync(new[] { new CheckInAnswer(session.Id, SessionRating.CouldNotFinish) });

            // Two weeks since the plan started: two steps back, held at level 0.
            Assert.AreEqual(0, (await SessionAsync(app, session.Name)).Progression!.Level);
        }

        [TestMethod]
        public async Task Mostly_skipped_sessions_are_suggested_to_stay_the_same()
        {
            Assert.AreEqual(SessionRating.Hard, TrainingCheckInService.Suggest(Array.Empty<SessionRating>(), done: 0, planned: 3));
            Assert.AreEqual(SessionRating.JustRight, TrainingCheckInService.Suggest(Array.Empty<SessionRating>(), done: 2, planned: 3));
            // The most common rating wins; on a tie, the harder one.
            Assert.AreEqual(SessionRating.Hard, TrainingCheckInService.Suggest(new[] { SessionRating.JustRight, SessionRating.Hard }, 2, 2));
            Assert.AreEqual(SessionRating.TooEasy, TrainingCheckInService.Suggest(new[] { SessionRating.TooEasy, SessionRating.TooEasy, SessionRating.Hard }, 3, 3));
            await Task.CompletedTask;
        }

        [TestMethod]
        public async Task A_hard_session_can_be_swapped_for_a_shorter_or_gentler_one()
        {
            var app = await WithPlanAsync(p => p.Equipment = Equipment.FullGym);
            var plan = await app.Plan.GetPlanAsync();
            var strength = plan.First(x => x.Sets == 3 && x.Reps != null);
            var library = await app.Library.GetAllAsync();
            var exercise = library.Single(x => x.Id == strength.ExerciseId);

            var swaps = await app.CheckIns.GetSwapsAsync(strength.Id);

            // Shorter ones first: one and two sets fewer.
            var shorter = swaps.Where(x => x.Kind == SwapKind.Shorter).ToList();
            CollectionAssert.AreEqual(new int?[] { 2, 1 }, shorter.Select(x => x.Replacement.Sets).ToArray());
            Assert.AreEqual("One set fewer", shorter[0].Reason);
            // Then gentler exercises for the same areas, not already in the plan.
            var gentler = swaps.Where(x => x.Kind == SwapKind.Gentler).ToList();
            Assert.IsTrue(gentler.Count is > 0 and <= TrainingCheckInService.MaxGentlerSwaps);
            foreach (var swap in gentler)
            {
                var easier = library.Single(x => x.Id == swap.Replacement.ExerciseId);
                Assert.IsTrue(easier.Met < exercise.Met);
                Assert.IsTrue((easier.MuscleGroups & exercise.MuscleGroups & ~MuscleGroups.FullBody) != 0);
                Assert.IsFalse(plan.Any(x => x.ExerciseId == easier.Id));
                StringAssert.StartsWith(swap.Reason, "Easier, works ");
            }

            app.Clock.Advance(TimeSpan.FromDays(7));
            var result = await app.CheckIns.ApplyAsync(new[] { new CheckInAnswer(strength.Id, SessionRating.Hard, Swap: swaps.ToList().IndexOf(gentler[0])) });

            // The swap keeps the session's id and days, and starts its progression over.
            var swapped = (await app.Plan.GetPlanAsync()).Single(x => x.Id == strength.Id);
            Assert.AreEqual(gentler[0].Replacement.ExerciseId, swapped.ExerciseId);
            CollectionAssert.AreEquivalent(strength.Days.ToArray(), swapped.Days.ToArray());
            Assert.AreEqual(0, swapped.Progression!.Level);
            Assert.IsTrue(swapped.Progression.ByFeedback);
            Assert.IsTrue(swapped.EstimatedCalories > 0);
            StringAssert.StartsWith(result.Changes.Single(), $"{strength.Name}: swapped for ");
        }

        [TestMethod]
        public async Task Cardio_can_be_made_shorter()
        {
            var app = await WithPlanAsync(p => { p.TrainingGoals = TrainingGoals.Stamina; p.Style = SessionStyle.Steady; });
            var run = (await app.Plan.GetPlanAsync()).First(x => x.Sets == null && x.DurationMinutes >= 40);

            var shorter = (await app.CheckIns.GetSwapsAsync(run.Id)).Where(x => x.Kind == SwapKind.Shorter).ToList();

            Assert.AreEqual(2, shorter.Count);
            Assert.IsTrue(shorter[0].Replacement.DurationMinutes < run.DurationMinutes);
            Assert.IsTrue(shorter[1].Replacement.DurationMinutes < shorter[0].Replacement.DurationMinutes);
            Assert.IsTrue(shorter[1].Replacement.EstimatedCalories < run.EstimatedCalories);
            Assert.AreEqual("Half as long", shorter[1].Reason);
        }

        [TestMethod]
        public async Task A_fixed_schedule_has_no_check_ins()
        {
            var app = await WithPlanAsync(p => p.ProgressionMode = ProgressionMode.Schedule);
            app.Clock.Advance(TimeSpan.FromDays(30));

            Assert.IsNull(await app.CheckIns.GetCheckInAsync());
            Assert.IsTrue((await app.Plan.GetPlanAsync()).All(x => x.Progression is null or { ByFeedback: false }));
            // It can still be looked at on request.
            Assert.IsNotNull(await app.CheckIns.GetCheckInAsync(onlyIfDue: false));
        }

        [TestMethod]
        public async Task The_assistant_rates_sessions_and_runs_the_check_in()
        {
            var app = await WithPlanAsync();
            var session = (await app.Plan.GetSessionsAsync(Monday)).First().Exercise;

            var rated = await app.Tools.RateSessionAsync(session.Id, SessionRating.TooEasy);
            Assert.AreEqual(SessionRating.TooEasy, rated.Rating);
            // Rating again changes the same entry.
            await app.Tools.RateSessionAsync(session.Id, SessionRating.JustRight);
            var entries = (await app.Tracking.GetTimeSeriesEntries(Monday)).OfType<ExcersizeEntry>().Where(x => x.PlannedExerciseId == session.Id).ToList();
            Assert.AreEqual(SessionRating.JustRight, entries.Single().Rating);
            await Assert.ThrowsExceptionAsync<ArgumentException>(() => app.Tools.RateSessionAsync(Guid.NewGuid(), SessionRating.Hard));

            var checkIn = await app.Tools.GetCheckInAsync();
            Assert.IsNotNull(checkIn);
            Assert.IsFalse(checkIn.IsDue);
            var swaps = await app.Tools.GetSwapsAsync(session.Id);
            Assert.IsTrue(swaps.Count > 0);
            await app.Tools.ApplyCheckInAsync(new() { new CheckInAnswer(session.Id, SessionRating.TooEasy) });
            Assert.AreEqual(2, (await SessionAsync(app, session.Name)).Progression!.Level);

            var json = System.Text.Json.JsonSerializer.Serialize(checkIn, ApplicationLibrary.HealthPlan.Agent.HealthPlanTools.JsonOptions);
            StringAssert.Contains(json, "\"suggestedRating\":\"JustRight\"");
        }
    }
}
