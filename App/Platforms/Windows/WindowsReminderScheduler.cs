using ApplicationLibrary.HealthPlan;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.Security;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace App.Platforms.Windows
{
    /// <summary>
    /// Scheduled Windows toasts. The app isn't packaged, so it registers its own app id under the current user
    /// (the documented route for unpackaged apps); Windows then shows the toast at the set time even if the app is closed.
    /// </summary>
    internal sealed class WindowsReminderScheduler : IReminderScheduler
    {
        private const string AppId = "SimpleCalorieTracker";
        private readonly ILogger<WindowsReminderScheduler> _log;
        private bool _registered;

        public WindowsReminderScheduler(ILogger<WindowsReminderScheduler> log) => _log = log;

        public Task ScheduleAsync(Reminder reminder)
        {
            Run(notifier =>
            {
                Remove(notifier, reminder.Id);
                if (reminder.At <= DateTime.Now) return;
                var xml = new XmlDocument();
                xml.LoadXml($"<toast><visual><binding template=\"ToastGeneric\"><text>{SecurityElement.Escape(reminder.Title)}</text>"
                    + $"<text>{SecurityElement.Escape(reminder.Message)}</text></binding></visual></toast>");
                notifier.AddToSchedule(new ScheduledToastNotification(xml, new DateTimeOffset(reminder.At)) { Id = reminder.Id });
            });
            return Task.CompletedTask;
        }

        public Task CancelAsync(string id)
        {
            Run(notifier => Remove(notifier, id));
            return Task.CompletedTask;
        }

        private static void Remove(ToastNotifier notifier, string id)
        {
            foreach (var scheduled in notifier.GetScheduledToastNotifications().Where(x => x.Id == id))
                notifier.RemoveFromSchedule(scheduled);
        }

        /// <summary>A reminder that can't be set must never break saving the plan: it's logged and skipped.</summary>
        private void Run(Action<ToastNotifier> action)
        {
            try
            {
                if (!_registered)
                {
                    using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{AppId}");
                    key.SetValue("DisplayName", "Simple Calorie Tracker");
                    _registered = true;
                }
                action(ToastNotificationManager.CreateToastNotifier(AppId));
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "The check-in reminder could not be updated.");
            }
        }
    }
}
