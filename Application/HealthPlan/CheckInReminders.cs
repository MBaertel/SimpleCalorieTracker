using ApplicationServices.EventRouting.Events.PlanEvents;
using ApplicationServices.EventRouting.Services;
using Domain.Health;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>A notification at a set time, shown by the system even when the app isn't running.</summary>
    public sealed record Reminder(string Id, DateTime At, string Title, string Message);

    /// <summary>The platform's notifications. Scheduling an id again replaces the earlier one.</summary>
    public interface IReminderScheduler
    {
        Task ScheduleAsync(Reminder reminder);
        Task CancelAsync(string id);
    }

    /// <summary>Platforms without notifications.</summary>
    public sealed class NoReminders : IReminderScheduler
    {
        public Task ScheduleAsync(Reminder reminder) => Task.CompletedTask;
        public Task CancelAsync(string id) => Task.CompletedTask;
    }

    /// <summary>
    /// Keeps the training check-in reminders in step with the profile: one on the day the check-in is due and on the
    /// <see cref="DaysAfter"/> days after it, at the user's time, until the check-in is done. Refreshed whenever the
    /// profile is saved (a check-in moves the next one); the app also calls <see cref="UpdateAsync"/> when it starts.
    /// </summary>
    public sealed class CheckInReminders
    {
        /// <summary>Further reminders on the days after the due day, in case the first is missed.</summary>
        public const int DaysAfter = 2;
        // Short: Windows allows ids of at most 16 characters.
        public const string IdPrefix = "checkin-";

        private readonly IReminderScheduler _scheduler;
        private readonly TimeProvider _clock;

        public CheckInReminders(IReminderScheduler scheduler, IEventBus eventBus, TimeProvider? clock = null)
        {
            _scheduler = scheduler;
            _clock = clock ?? TimeProvider.System;
            eventBus.Subscribe<ProfileChanged>(e => UpdateAsync(e.Profile));
        }

        public async Task UpdateAsync(HealthProfile? profile)
        {
            var now = _clock.GetLocalNow().DateTime;
            var times = Times(profile, now);
            for (var i = 0; i <= DaysAfter; i++)
            {
                var id = IdPrefix + i;
                if (i < times.Count)
                    await _scheduler.ScheduleAsync(new Reminder(id, times[i], "Training check-in",
                        "How did your sessions go? Rate them to set the next ones."));
                else
                    await _scheduler.CancelAsync(id);
            }
        }

        /// <summary>
        /// When to remind: the due day and the days after it at the chosen time, leaving out times already passed.
        /// None when reminders are off or the plan doesn't use check-ins.
        /// </summary>
        public static IReadOnlyList<DateTime> Times(HealthProfile? profile, DateTime now)
        {
            if (profile is not { CheckInReminder: true } || TrainingCheckInService.NextCheckIn(profile) is not { } due) return Array.Empty<DateTime>();
            var time = profile.CheckInReminderTime;
            // Overdue: keep reminding from today.
            var first = due.Date < now.Date ? now.Date : due.Date;
            return Enumerable.Range(0, DaysAfter + 1)
                .Select(i => first.AddDays(i) + time)
                .Where(x => x > now)
                .ToList();
        }
    }
}
