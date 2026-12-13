using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.HealthPlan.Agent;
using Domain.Health;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class CheckInRemindersTests
    {
        private sealed class FakeScheduler : IReminderScheduler
        {
            public Dictionary<string, Reminder> Scheduled { get; } = new();
            public Task ScheduleAsync(Reminder reminder) { Scheduled[reminder.Id] = reminder; return Task.CompletedTask; }
            public Task CancelAsync(string id) { Scheduled.Remove(id); return Task.CompletedTask; }
        }

        private static readonly DateTime Monday = new(2026, 12, 7, 8, 0, 0);

        private static HealthProfile Profile() => new()
        {
            PlanStartedOn = Monday.Date,
            ProgressionMode = ProgressionMode.Feedback,
            Progression = ProgressionRate.Steady,
            CheckInWeeks = 1,
        };

        [TestMethod]
        public void Reminds_on_the_due_day_and_the_two_after()
        {
            var times = CheckInReminders.Times(Profile(), Monday);
            CollectionAssert.AreEqual(new[] { Monday.Date.AddDays(7).AddHours(9), Monday.Date.AddDays(8).AddHours(9), Monday.Date.AddDays(9).AddHours(9) }, times.ToList());

            // Overdue: from today, leaving out today's time once it's passed.
            var late = Monday.Date.AddDays(12).AddHours(10);
            CollectionAssert.AreEqual(new[] { late.Date.AddDays(1).AddHours(9), late.Date.AddDays(2).AddHours(9) }, CheckInReminders.Times(Profile(), late).ToList());

            var evening = Profile();
            evening.CheckInReminderTime = new TimeSpan(18, 30, 0);
            Assert.AreEqual(Monday.Date.AddDays(7).Add(new TimeSpan(18, 30, 0)), CheckInReminders.Times(evening, Monday)[0]);
        }

        [TestMethod]
        public void No_reminders_when_off_or_without_check_ins()
        {
            var off = Profile();
            off.CheckInReminder = false;
            Assert.AreEqual(0, CheckInReminders.Times(off, Monday).Count);
            var schedule = Profile();
            schedule.ProgressionMode = ProgressionMode.Schedule;
            Assert.AreEqual(0, CheckInReminders.Times(schedule, Monday).Count);
            Assert.AreEqual(0, CheckInReminders.Times(null, Monday).Count);
        }

        [TestMethod]
        public async Task Saving_the_profile_or_checking_in_moves_the_reminders()
        {
            var app = new TestApp(Monday);
            var scheduler = new FakeScheduler();
            _ = new CheckInReminders(scheduler, app.Bus, app.Clock);
            await app.Tracking.AddWeightEntry(70);
            var profile = PlanProfiles.Female();
            profile.CheckInWeeks = 1;
            await app.HealthPlan.ApplyAsync(await app.HealthPlan.PreviewAsync(profile));
            Assert.AreEqual(3, scheduler.Scheduled.Count);
            Assert.AreEqual(Monday.Date.AddDays(7).AddHours(9), scheduler.Scheduled[CheckInReminders.IdPrefix + "0"].At);
            Assert.AreEqual("Training check-in", scheduler.Scheduled[CheckInReminders.IdPrefix + "0"].Title);

            // The check-in moves the next one a week on.
            app.Clock.Advance(TimeSpan.FromDays(7.5));
            await app.CheckIns.ApplyAsync(Array.Empty<CheckInAnswer>());
            Assert.AreEqual(Monday.Date.AddDays(14).AddHours(9), scheduler.Scheduled[CheckInReminders.IdPrefix + "0"].At);

            // Through the assistant: a later time, then off.
            await app.Tools.UpdateProfileAsync(new ProfileUpdate { CheckInReminderTime = new TimeSpan(19, 0, 0) });
            Assert.AreEqual(Monday.Date.AddDays(14).AddHours(19), scheduler.Scheduled[CheckInReminders.IdPrefix + "0"].At);
            await app.Tools.UpdateProfileAsync(new ProfileUpdate { CheckInReminder = false });
            Assert.AreEqual(0, scheduler.Scheduled.Count);
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
                app.Tools.UpdateProfileAsync(new ProfileUpdate { CheckInReminderTime = TimeSpan.FromHours(25) }));
        }
    }
}
