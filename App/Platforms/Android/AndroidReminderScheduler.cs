using Android.App;
using Android.Content;
using ApplicationLibrary.HealthPlan;
using Microsoft.Extensions.Logging;
using AndroidApp = Android.App.Application;

namespace App.Platforms.Android
{
    /// <summary>
    /// Reminders through the alarm manager: at the set time <see cref="ReminderReceiver"/> posts the notification.
    /// Alarms don't survive a restart of the phone; the app sets them again each time it starts.
    /// </summary>
    internal sealed class AndroidReminderScheduler : IReminderScheduler
    {
        private readonly ILogger<AndroidReminderScheduler> _log;
        private bool _askedPermission;

        public AndroidReminderScheduler(ILogger<AndroidReminderScheduler> log) => _log = log;

        public async Task ScheduleAsync(Reminder reminder)
        {
            try
            {
                // Android 13 and later ask before an app may notify; asked once, when the first reminder is set.
                if (!_askedPermission && OperatingSystem.IsAndroidVersionAtLeast(33))
                {
                    _askedPermission = true;
                    await MainThread.InvokeOnMainThreadAsync(() => Permissions.RequestAsync<Permissions.PostNotifications>());
                }
                var alarms = (AlarmManager?)AndroidApp.Context.GetSystemService(Context.AlarmService);
                if (alarms == null || reminder.At <= DateTime.Now) { Cancel(reminder.Id); return; }
                var when = new DateTimeOffset(reminder.At).ToUnixTimeMilliseconds();
                // Inexact (no exact-alarm permission needed): Android may deliver it a few minutes late.
                alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, when, Intent(reminder.Id, reminder.Title, reminder.Message));
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "The check-in reminder could not be set.");
            }
        }

        public Task CancelAsync(string id)
        {
            try { Cancel(id); }
            catch (Exception ex) { _log.LogWarning(ex, "The check-in reminder could not be cancelled."); }
            return Task.CompletedTask;
        }

        private static void Cancel(string id)
        {
            var alarms = (AlarmManager?)AndroidApp.Context.GetSystemService(Context.AlarmService);
            alarms?.Cancel(Intent(id, string.Empty, string.Empty));
        }

        private static PendingIntent Intent(string id, string title, string message)
        {
            var intent = new Intent(AndroidApp.Context, typeof(ReminderReceiver))
                .SetAction("reminder:" + id)
                .PutExtra(ReminderReceiver.TitleKey, title)
                .PutExtra(ReminderReceiver.MessageKey, message)
                .PutExtra(ReminderReceiver.IdKey, id);
            return PendingIntent.GetBroadcast(AndroidApp.Context, id.GetHashCode(), intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
        }
    }

    /// <summary>Posts a reminder's notification; tapping it opens the app.</summary>
    [BroadcastReceiver(Enabled = true, Exported = false)]
    public sealed class ReminderReceiver : BroadcastReceiver
    {
        public const string TitleKey = "title", MessageKey = "message", IdKey = "id";
        private const string ChannelId = "reminders";

        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context == null || intent == null) return;
            var manager = (NotificationManager?)context.GetSystemService(Context.NotificationService);
            if (manager == null) return;
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
                manager.CreateNotificationChannel(new NotificationChannel(ChannelId, "Reminders", NotificationImportance.Default));

            var open = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName!);
            var tap = open == null ? null : PendingIntent.GetActivity(context, 0, open, PendingIntentFlags.Immutable);
            var builder = OperatingSystem.IsAndroidVersionAtLeast(26) ? new Notification.Builder(context, ChannelId) : new Notification.Builder(context);
            var notification = builder
                .SetSmallIcon(Resource.Mipmap.appicon)
                .SetContentTitle(intent.GetStringExtra(TitleKey))
                .SetContentText(intent.GetStringExtra(MessageKey))
                .SetAutoCancel(true)
                .SetContentIntent(tap)
                .Build();
            manager.Notify(intent.GetStringExtra(IdKey)?.GetHashCode() ?? 0, notification);
        }
    }
}
