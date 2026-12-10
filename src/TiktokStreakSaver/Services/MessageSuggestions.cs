namespace TiktokStreakSaver.Services;

/// <summary>Built-in message ideas by mood and time of day. Fully local.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class MessageSuggestions
{
    public static readonly string[] Moods = { "Chill", "Funny", "Sweet", "Hype" };

    private static readonly string[][] Lines =
    {
        new[] { "just keeping our streak going", "streak check, no stress", "dropping by for the streak", "easy streak for today", "here for the streak, stay cool" },
        new[] { "streak delivery, please sign here", "the streak police sent me", "feeding our streak, it was hungry", "this is your daily dose of me", "plot twist: it's the streak again" },
        new[] { "thinking of you, also streak", "hope you're doing great today", "our streak makes me smile", "sending a little hello your way", "you're worth the daily streak" },
        new[] { "LET'S GO, streak stays alive!", "another day, another W for us", "we are not losing this streak!", "streak mode fully on", "unstoppable duo, keep it going!" },
    };

    /// <summary>Three ideas; <paramref name="page"/> rotates through the pool.</summary>
    public static List<string> Get(int mood, int page, DateTime now)
    {
        var greeting = now.Hour switch
        {
            >= 5 and < 12 => "good morning",
            >= 12 and < 17 => "good afternoon",
            >= 17 and < 22 => "good evening",
            _ => "good night"
        };
        var pool = Lines[Math.Clamp(mood, 0, Lines.Length - 1)];
        return new List<string>
        {
            $"{greeting}! {pool[page % pool.Length]}",
            pool[(page + 1) % pool.Length],
            pool[(page + 2) % pool.Length]
        };
    }
}
