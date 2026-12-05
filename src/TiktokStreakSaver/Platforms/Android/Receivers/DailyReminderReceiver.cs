using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using TiktokStreakSaver;
using TiktokStreakSaver.Services;
using TiktokStreakSaver.Platforms.Android;

namespace TiktokStreakSaver.Platforms.Android.Receivers;

/// <summary>
/// Fires at the reminder time. If today has no successful run, posts a local notification.
/// Always re-arms tomorrow's reminder when the feature is still enabled.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
[BroadcastReceiver(Name = AppConstants.PackageName + ".Receivers.DailyReminderReceiver", Enabled = true, Exported = false)]
public class DailyReminderReceiver : BroadcastReceiver
{
    private const string ChannelId = "daily_reminder_channel";
    private const string ChannelName = "Daily streak reminder";
    private const int NotificationId = 2001;

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context == null || intent == null) return;
        if (intent.Action != DailyReminderScheduler.ActionDailyReminder) return;

        var settings = new SettingsService();
        if (!settings.GetDailyReminderEnabled())
            return;

        if (!ReminderPolicy.HasSuccessfulRunOn(settings.GetRunHistory(), DateTime.Now))
            PostNotification(context);

        // Re-arm tomorrow's reminder regardless of today's outcome.
        DailyReminderScheduler.Sync(context);
    }

    private static void PostNotification(Context context)
    {
        var manager = (NotificationManager?)context.GetSystemService(Context.NotificationService);
        if (manager == null) return;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O && manager.GetNotificationChannel(ChannelId) == null)
        {
            var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Default);
            manager.CreateNotificationChannel(channel);
        }

        var openApp = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName ?? string.Empty);
        var pending = openApp == null
            ? null
            : PendingIntent.GetActivity(context, 0, openApp, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var builder = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetContentTitle("Streak not sent yet today")
            .SetContentText("Open Streak Saver to keep your streaks alive.")
            .SetAutoCancel(true);

        if (pending != null)
            builder.SetContentIntent(pending);

        manager.Notify(NotificationId, builder.Build());
    }
}
