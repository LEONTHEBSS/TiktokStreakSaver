namespace TiktokStreakSaver.Services;

/// <summary>Consecutive days on which the app was opened.</summary>
public static class UsageStreak
{
    private const string CountKey = "usage_streak";
    private const string DayKey = "usage_streak_day";

    public static int Days => Preferences.Default.Get(CountKey, 0);

    public static void Touch()
    {
        var today = DateTime.Today;
        var last = new DateTime(Preferences.Default.Get(DayKey, 0L));
        if (last == today) return;
        Preferences.Default.Set(CountKey, last == today.AddDays(-1) ? Days + 1 : 1);
        Preferences.Default.Set(DayKey, today.Ticks);
    }
}
