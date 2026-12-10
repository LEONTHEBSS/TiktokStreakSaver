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
    public const string ExtraIntendedDate = "intended_date";
    private const int ReminderRequestCode = 1002;
    public const string ActionBeforeSend = AppConstants.PackageName + ".ACTION_BEFORE_SEND";
    public const string ExtraMinutes = "minutes_before";

    /// <summary>Arms the reminders 60 and 10 minutes before the next scheduled send, or cancels them.</summary>
    private static void SyncBeforeSend(Context context, SettingsService settings)
    {
        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager == null) return;

        var send = settings.GetDailyReminderEnabled() && settings.IsScheduled() ? settings.GetNextAlarmTime() : null;
        foreach (var (minutes, code) in new[] { (60, 1003), (10, 1004) })
        {
            var intent = new Intent(context, typeof(DailyReminderReceiver));
            intent.SetAction(ActionBeforeSend);
            intent.PutExtra(ExtraMinutes, minutes);
            var pending = PendingIntent.GetBroadcast(context, code, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
            if (pending == null) continue;

            var at = send?.AddMinutes(-minutes);
            if (at > DateTime.Now)
                alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, new DateTimeOffset(at.Value).ToUnixTimeMilliseconds(), pending);
            else if (send == null)
                alarmManager.Cancel(pending);
        }
    }

    /// <summary>Arms the next reminder if the feature is enabled; otherwise cancels it.</summary>
    public static void Sync(Context context)
    {
        var settings = new SettingsService();
        SyncBeforeSend(context, settings);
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

        var pendingIntent = BuildPendingIntent(context, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable, triggerTime.Date);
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

    private static PendingIntent? BuildPendingIntent(Context context, PendingIntentFlags flags, DateTime? intendedDate = null)
    {
        var intent = new Intent(context, typeof(DailyReminderReceiver));
        intent.SetAction(ActionDailyReminder);
        if (intendedDate.HasValue)
            intent.PutExtra(ExtraIntendedDate, intendedDate.Value.Ticks);
        return PendingIntent.GetBroadcast(context, ReminderRequestCode, intent, flags);
    }
}
