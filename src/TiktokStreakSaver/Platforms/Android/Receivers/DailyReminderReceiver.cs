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
        if (intent.Action == DailyReminderScheduler.ActionBeforeSend)
        {
            var current = new SettingsService();
            var minutes = intent.GetIntExtra(DailyReminderScheduler.ExtraMinutes, 10);
            if (current.GetDailyReminderEnabled() && !ReminderPolicy.HasSuccessfulRunOn(current.GetRunHistory(), DateTime.Today))
                Post(context,
                    Loc.Hebrew ? (minutes == 60 ? "הרצף יישלח בעוד שעה" : $"הרצף יישלח בעוד {minutes} דקות") : $"Streak sends in {minutes} minutes",
                    Loc.Hebrew ? "השאירו את הטלפון דלוק ומחובר לאינטרנט." : "Keep the phone on and connected.");
            return;
        }
        if (intent.Action != DailyReminderScheduler.ActionDailyReminder) return;

        var settings = new SettingsService();
        if (!settings.GetDailyReminderEnabled())
            return;

        // A delayed alarm may arrive after midnight: judge the day it was set for.
        var ticks = intent.GetLongExtra(DailyReminderScheduler.ExtraIntendedDate, 0L);
        var day = ticks > 0 ? new DateTime(ticks) : DateTime.Today;

        if (!ReminderPolicy.HasSuccessfulRunOn(settings.GetRunHistory(), day))
            PostNotification(context, day < DateTime.Today);

        // Re-arm tomorrow's reminder regardless of today's outcome.
        DailyReminderScheduler.Sync(context);
    }

    private static void PostNotification(Context context, bool late) => Post(context,
        late ? "Streak was not sent yesterday" : "Streak not sent yet today",
        "Open Streak Saver to keep your streaks alive.");

    private static void Post(Context context, string title, string text)
    {
        var manager = (NotificationManager?)context.GetSystemService(Context.NotificationService);
        if (manager == null) return;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O && manager.GetNotificationChannel(ChannelId) == null)
        {
            var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Default);
            manager.CreateNotificationChannel(channel);
        }

        // Open MainActivity directly: the launcher entry is an alias that the icon picker may disable.
        var openApp = new Intent(context, typeof(MainActivity));
        openApp.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop | ActivityFlags.SingleTop);
        var pending = PendingIntent.GetActivity(context, 0, openApp, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var builder = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetContentTitle(title)
            .SetContentText(text)
            .SetAutoCancel(true);

        if (pending != null)
            builder.SetContentIntent(pending);

        manager.Notify(NotificationId, builder.Build());
    }
}
