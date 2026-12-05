using TiktokStreakSaver.Models;

namespace TiktokStreakSaver.Services;

/// <summary>
/// Pure, platform-independent rules for the daily reminder.
/// Kept free of Android/iOS types so it can be reasoned about and tested on its own.
/// </summary>
public static class ReminderPolicy
{
    public const int DefaultHour = 22;
    public const int DefaultMinute = 30;

    /// <summary>True when the history contains a successful run whose local date equals <paramref name="day"/>.</summary>
    public static bool HasSuccessfulRunOn(IEnumerable<StreakRunResult> history, DateTime day)
    {
        return history.Any(r => r.Success && r.RunTime.Date == day.Date);
    }

    /// <summary>
    /// The next moment the reminder should fire: today at hh:mm if still in the future,
    /// otherwise tomorrow at hh:mm.
    /// </summary>
    public static DateTime NextReminderTime(DateTime now, int hour, int minute)
    {
        var target = now.Date.AddHours(Math.Clamp(hour, 0, 23)).AddMinutes(Math.Clamp(minute, 0, 59));
        return target > now ? target : target.AddDays(1);
    }
}
