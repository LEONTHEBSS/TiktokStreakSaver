using Android.App;
using Android.Content;
using Android.OS;
using TiktokStreakSaver.Platforms.Android.Receivers;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Platforms.Android;

/// <summary>
/// Schedules the local "you haven't kept your streak today" reminder.
/// Uses its own alarm and request code so it never interferes with the streak run alarm.
/// The reminder does not touch TikTok: it only reads local run history.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class DailyReminderScheduler
{
    public const string ActionDailyReminder = AppConstants.PackageName + ".ACTION_DAILY_REMINDER";
    private const int ReminderRequestCode = 1002;

    /// <summary>Arms the next reminder if the feature is enabled; otherwise cancels it.</summary>
    public static void Sync(Context context)
    {
        var settings = new SettingsService();
        if (!settings.GetDailyReminderEnabled())
        {
            Cancel(context);
            return;
        }

        var next = ReminderPolicy.NextReminderTime(
            DateTime.Now,
            settings.GetDailyReminderHour(),
            settings.GetDailyReminderMinute());

        ScheduleAt(context, next);
    }

    public static void ScheduleAt(Context context, DateTime triggerTime)
    {
        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager == null) return;

        var pendingIntent = BuildPendingIntent(context, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
        var triggerAtMillis = new DateTimeOffset(triggerTime).ToUnixTimeMilliseconds();

        // Inexact is fine for a reminder; it avoids needing SCHEDULE_EXACT_ALARM for this feature.
        alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
        System.Diagnostics.Debug.WriteLine($"DailyReminder: scheduled for {triggerTime}");
    }

    public static void Cancel(Context context)
    {
        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager == null) return;

        var pendingIntent = BuildPendingIntent(context, PendingIntentFlags.NoCreate | PendingIntentFlags.Immutable);
        if (pendingIntent != null)
            alarmManager.Cancel(pendingIntent);
    }

    private static PendingIntent? BuildPendingIntent(Context context, PendingIntentFlags flags)
    {
        var intent = new Intent(context, typeof(DailyReminderReceiver));
        intent.SetAction(ActionDailyReminder);
        return PendingIntent.GetBroadcast(context, ReminderRequestCode, intent, flags);
    }
}
