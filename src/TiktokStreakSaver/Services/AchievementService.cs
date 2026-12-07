using System.Globalization;
using TiktokStreakSaver.Models;

namespace TiktokStreakSaver.Services;

public sealed record Achievement(string Id, string Icon, string Title, string Description, int Current, int Target, bool Unlocked);

public sealed record StreakSummary(int CurrentStreak, int BestStreak, int TotalSent);

/// <summary>
/// Derives streaks and badges from real run data. Run history only keeps the last 50 runs,
/// so successful days and unlocked badges are remembered separately.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class AchievementService
{
    private const string DaysKey = "achievement_days";
    private const string UnlockedKey = "achievement_unlocked";
    private const string TotalKey = "achievement_total_sent";
    private const string DayFormat = "yyyyMMdd";

    public static StreakSummary GetSummary(SettingsService settings, List<StreakRunResult>? history = null)
    {
        history ??= settings.GetRunHistory();

        var stored = Preferences.Default.Get(DaysKey, string.Empty);
        var days = new SortedSet<DateTime>();
        foreach (var part in stored.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (DateTime.TryParseExact(part, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
                days.Add(day);
        }

        foreach (var run in history)
        {
            if (run.FriendResults.Any(r => r.Success))
                days.Add(run.RunTime.Date);
        }

        var joined = string.Join(',', days.TakeLast(400).Select(d => d.ToString(DayFormat, CultureInfo.InvariantCulture)));
        if (joined != stored)
            Preferences.Default.Set(DaysKey, joined);

        int best = 0, length = 0;
        DateTime? previous = null;
        foreach (var day in days)
        {
            length = previous.HasValue && day == previous.Value.AddDays(1) ? length + 1 : 1;
            best = Math.Max(best, length);
            previous = day;
        }

        // Today may not have been sent yet, so a streak ending yesterday is still alive.
        var cursor = days.Contains(DateTime.Today) ? DateTime.Today : DateTime.Today.AddDays(-1);
        int current = 0;
        while (days.Contains(cursor))
        {
            current++;
            cursor = cursor.AddDays(-1);
        }

        int storedTotal = Preferences.Default.Get(TotalKey, 0);
        int total = Math.Max(storedTotal, history.Sum(r => r.FriendResults.Count(f => f.Success)));
        total = Math.Max(total, settings.GetFriendsList().Sum(f => f.SuccessCount));
        if (total != storedTotal)
            Preferences.Default.Set(TotalKey, total);

        return new StreakSummary(current, best, total);
    }

    public static List<Achievement> GetAchievements(SettingsService settings, StreakSummary summary)
    {
        int friends = settings.GetEnabledFriends().Count;
        var unlocked = Preferences.Default.Get(UnlockedKey, string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.Ordinal);
        int before = unlocked.Count;

        Achievement Make(string id, string icon, string title, string description, int current, int target)
        {
            if (current >= target)
                unlocked.Add(id);
            bool done = unlocked.Contains(id);
            return new Achievement(id, icon, title, description, done ? target : current, target, done);
        }

        var list = new List<Achievement>
        {
            Make("first", "sprout", "First spark", "Send your first streak message", summary.TotalSent, 1),
            Make("days3", "spark", "Warming up", "3 days in a row", summary.BestStreak, 3),
            Make("days7", "flame", "One week", "7 days in a row", summary.BestStreak, 7),
            Make("days30", "bolt", "One month", "30 days in a row", summary.BestStreak, 30),
            Make("days100", "diamond", "Diamond", "100 days in a row", summary.BestStreak, 100),
            Make("days365", "rocket", "One year", "365 days in a row", summary.BestStreak, 365),
            Make("squad", "people", "Squad", "5 friends enabled", friends, 5),
            Make("sent100", "crown", "Streak royalty", "100 messages sent", summary.TotalSent, 100),
        };

        if (unlocked.Count != before)
            Preferences.Default.Set(UnlockedKey, string.Join(',', unlocked));

        return list;
    }

    public static void Reset()
    {
        Preferences.Default.Remove(DaysKey);
        Preferences.Default.Remove(UnlockedKey);
        Preferences.Default.Remove(TotalKey);
    }
}
