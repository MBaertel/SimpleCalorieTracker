using Domain.Health;
using Domain.Tracking;
using Presentation.ViewModels;
using Tests.Application.HealthPlan;

namespace Tests.Presentation
{
    [TestClass]
    public class CheckInViewModelTests : UiTest
    {
        /// <summary>A plan started on <see cref="UiApp.DefaultNow"/> with weekly check-ins, strength only, no warm-up.</summary>
        private static async Task<UiApp> WithPlanAsync()
        {
            var app = new UiApp();
            await app.Backend.Tracking.AddWeightEntry(70);
            var profile = PlanProfiles.Female();
            profile.TrainingGoals = TrainingGoals.MuscleMass;
            profile.SessionsPerWeek = 2;
            profile.CheckInWeeks = 1;
            profile.IncludeWarmUp = profile.IncludeCoolDown = false;
            await app.Backend.HealthPlan.ApplyAsync(await app.Backend.HealthPlan.PreviewAsync(profile));
            return app;
        }

        [TestMethod]
        public async Task Logging_a_session_takes_the_amounts_done_and_how_it_went()
        {
            var app = await WithPlanAsync();
            var home = app.Get<HomeViewModel>();
            // Find a day with a session: today or one of the days before.
            await home.ActivateAsync();
            while (!home.HasSessions) await home.PreviousDayCommand.RunAsync();
            var planned = home.Sessions[0].Exercise;

            await home.LogSessionCommand.RunAsync(home.Sessions[0]);
            var vm = app.Navigation.Pushed<LogSessionViewModel>();
            await vm.ActivateAsync();
            Assert.AreEqual(planned.Name, vm.Title);
            StringAssert.StartsWith(vm.Subtitle, $"Planned {planned.Sets} × {planned.Reps}");
            Assert.IsTrue(vm.IsStrength);
            Assert.IsFalse(vm.IsTimed);
            Assert.AreEqual(planned.Sets.ToString(), vm.Sets); // prefilled with the plan
            Assert.AreEqual(planned.Reps.ToString(), vm.Reps);
            Assert.IsTrue(vm.ShowsRatings);
            Assert.IsNull(vm.Rating);

            // A rating is optional; tapping it again clears it.
            var hard = vm.Ratings.Single(x => x.Rating == SessionRating.Hard);
            vm.SelectRatingCommand.Execute(hard);
            vm.SelectRatingCommand.Execute(hard);
            Assert.IsNull(vm.Rating);
            vm.SelectRatingCommand.Execute(hard);

            vm.Sets = "lots";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Sets must be a whole number, 0 or more.", vm.Error);
            vm.Sets = (planned.Sets - 1).ToString();
            vm.Reps = "8";
            vm.Weight = "12.5";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual(1, app.Navigation.Pops);

            var entry = (await app.Backend.Tracking.GetTimeSeriesEntries(home.SelectedDate)).OfType<ExcersizeEntry>()
                .Single(x => x.PlannedExerciseId == planned.Id);
            Assert.AreEqual(SessionRating.Hard, entry.Rating);
            Assert.AreEqual(new SessionResult(planned.Sets - 1, 8, 12.5m), entry.Result);
            // Fewer sets, less time and fewer calories.
            Assert.IsTrue(entry.DurationMinutes < planned.DurationMinutes);
            Assert.IsTrue(entry.CaloriesBurned < planned.EstimatedCalories);
        }

        [TestMethod]
        public async Task A_fixed_schedule_doesnt_ask_for_a_rating()
        {
            var app = new UiApp();
            await app.Backend.HealthPlan.SaveProfileAsync(new HealthProfile { ProgressionMode = ProgressionMode.Schedule });
            await app.Backend.Plan.SaveAsync(new PlannedExercise(Guid.NewGuid(), "Run", Enum.GetValues<DayOfWeek>()) { DurationMinutes = 30, EstimatedCalories = 300 });
            var home = app.Get<HomeViewModel>();
            await home.ActivateAsync();

            await home.LogSessionCommand.RunAsync(home.Sessions[0]);
            var vm = app.Navigation.Pushed<LogSessionViewModel>();
            await vm.ActivateAsync();
            Assert.IsFalse(vm.ShowsRatings);
            Assert.IsTrue(vm.IsTimed);
            Assert.AreEqual("30", vm.Minutes);
            vm.Minutes = "0";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Minutes must be a whole number above 0.", vm.Error);
            vm.Minutes = "45";
            await vm.SaveCommand.RunAsync();

            await home.ActivateAsync();
            var entry = (await app.Backend.Tracking.GetTimeSeriesEntries(home.SelectedDate)).OfType<ExcersizeEntry>().Single();
            Assert.AreEqual(45, entry.DurationMinutes);
            Assert.AreEqual(450m, entry.CaloriesBurned);
            Assert.IsNull(entry.Result); // minutes live in the duration
            Assert.IsTrue(home.Sessions[0].IsDone);
        }

        [TestMethod]
        public async Task The_check_in_shows_amounts_and_suggests_from_them()
        {
            var app = await WithPlanAsync();
            var plan = await app.Backend.Plan.GetPlanAsync();
            var session = plan.First(x => x.Sets >= 3);
            // Unrated, but fewer reps than planned every time.
            for (var day = UiApp.DefaultNow.Date; day < UiApp.DefaultNow.Date.AddDays(7); day = day.AddDays(1))
                if (session.IsPlannedOn(day)) await app.Backend.Plan.LogSessionAsync(session, day, done: new SessionResult(Reps: 6));
            app.Backend.Clock.Advance(TimeSpan.FromDays(7));

            var vm = app.Get<CheckInViewModel>();
            await vm.ActivateAsync();
            var item = vm.Sessions.Single(x => x.Id == session.Id);
            Assert.AreEqual(SessionRating.CouldNotFinish, item.Rating);
            StringAssert.Contains(item.Summary, "less than planned");
            StringAssert.Contains(item.Summary, $"last {session.Sets} × 6");
            Assert.IsTrue(item.HasSwaps); // too hard: swaps offered straight away
        }

        [TestMethod]
        public async Task Home_offers_the_check_in_when_it_is_due()
        {
            var app = await WithPlanAsync();
            var home = app.Get<HomeViewModel>();
            await home.ActivateAsync();
            Assert.IsFalse(home.ShowCheckIn);

            app.Backend.Clock.Advance(TimeSpan.FromDays(7));
            await home.ActivateAsync();
            Assert.IsTrue(home.ShowCheckIn);
            StringAssert.StartsWith(home.CheckInText, "How did training go since ");

            await home.CheckInCommand.RunAsync();
            app.Navigation.Pushed<CheckInViewModel>();
        }

        [TestMethod]
        public async Task The_check_in_sets_levels_and_offers_swaps_for_hard_sessions()
        {
            var app = await WithPlanAsync();
            var plan = await app.Backend.Plan.GetPlanAsync();
            var easy = plan[0];
            var hard = plan.First(x => x.Sets >= 3 && x.Id != easy.Id);
            // Rated when logged during the week.
            for (var day = UiApp.DefaultNow.Date; day < UiApp.DefaultNow.Date.AddDays(7); day = day.AddDays(1))
            {
                if (easy.IsPlannedOn(day)) await app.Backend.Plan.LogSessionAsync(easy, day, SessionRating.TooEasy);
                if (hard.IsPlannedOn(day)) await app.Backend.Plan.LogSessionAsync(hard, day, SessionRating.JustRight);
            }
            app.Backend.Clock.Advance(TimeSpan.FromDays(7));

            var vm = app.Get<CheckInViewModel>();
            await vm.ActivateAsync();
            await vm.ActivateAsync(); // loads once
            StringAssert.Contains(vm.PeriodText, "confirm or change");
            var easyItem = vm.Sessions.Single(x => x.Id == easy.Id);
            var hardItem = vm.Sessions.Single(x => x.Id == hard.Id);
            Assert.AreEqual(SessionRating.TooEasy, easyItem.Rating);
            StringAssert.Contains(easyItem.Summary, "rated too easy");
            Assert.AreEqual("Two steps up", easyItem.Outcome);
            Assert.IsFalse(hardItem.HasSwaps);

            // Changing "just right" to "hard" offers swaps; the first choice keeps the session.
            await vm.SelectRatingCommand.RunAsync(hardItem.Ratings.Single(x => x.Rating == SessionRating.Hard));
            Assert.IsTrue(hardItem.HasSwaps);
            Assert.AreEqual("Stays the same", hardItem.Outcome);
            Assert.AreEqual("Keep it", hardItem.Swaps[0].Label);
            Assert.IsTrue(hardItem.Swaps[0].IsSelected);
            Assert.IsNull(hardItem.Swap);
            var shorter = hardItem.Swaps[1];
            Assert.AreEqual("One set fewer", shorter.Detail);
            vm.SelectSwapCommand.Execute(shorter);
            Assert.AreEqual(0, hardItem.Swap);
            Assert.AreEqual("Swapped", hardItem.Outcome);

            await vm.ApplyCommand.RunAsync();

            var after = await app.Backend.Plan.GetPlanAsync();
            Assert.AreEqual(2, after.Single(x => x.Id == easy.Id).Progression!.Level);
            Assert.AreEqual(hard.Sets - 1, after.Single(x => x.Id == hard.Id).Sets);
            var alert = app.Dialogs.Alerts.Single();
            Assert.AreEqual("Check-in done", alert.Title);
            StringAssert.Contains(alert.Message, $"{hard.Name}: swapped for ");
            Assert.AreEqual(1, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task Without_a_plan_there_is_nothing_to_check_in_on()
        {
            var app = new UiApp();
            var vm = app.Get<CheckInViewModel>();
            await vm.ActivateAsync();
            Assert.IsFalse(vm.HasSessions);
            StringAssert.StartsWith(vm.PeriodText, "There is no plan");
            await vm.LaterCommand.RunAsync();
            Assert.AreEqual(1, app.Navigation.Pops);
        }
    }
}
