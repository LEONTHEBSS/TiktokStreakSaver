namespace TiktokStreakSaver.Views;

/// <summary>
/// Own flame badge with a number. Colour, size and flicker grow by tier (7, 30, 100).
/// Shows the app's own streak count when the user entered one, otherwise its sent count, captioned as such.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class StreakBadge : VerticalStackLayout
{
    public StreakBadge(int? appStreak, int sentByApp, bool pending = false, string? label = null)
    {
        var value = appStreak ?? sentByApp;
        var tier = Floors.Count(floor => value >= floor);
        var size = 26 + Math.Min(tier, 6) * 2;
        Spacing = 0;
        WidthRequest = 52;
        VerticalOptions = LayoutOptions.Center;

        var flame = new FireView
        {
            Small = true, Tier = FireView.TierFor(value), Lit = !pending && value > 0,
            WidthRequest = size + 12, HeightRequest = size + 12, HorizontalOptions = LayoutOptions.Center
        };
        var number = new Label { FontFamily = Services.ThemeService.BoldFont, FontSize = 14, HorizontalOptions = LayoutOptions.Center };
        Motion.CountTo(number, value);
        number.TextColor = pending ? Color.FromArgb(Grey[0]) : Color.FromArgb(Tiers[tier][0]);
        var caption = new Label
        {
            Text = label ?? (appStreak.HasValue ? "app count" : "sent"),
            FontSize = 10, Opacity = 0.7, HorizontalOptions = LayoutOptions.Center
        };
        Children.Add(flame);
        Children.Add(number);
        Children.Add(caption);
        SemanticProperties.SetDescription(this, appStreak.HasValue
            ? $"Streak counted by this app: {value}"
            : $"{value} messages sent by this app");

    }

    // Milestones: yellow, orange, red, pink, blue, emerald, purple, gold, rainbow.
    private static readonly int[] Floors = { 7, 30, 60, 100, 200, 300, 500, 1000 };

    private static readonly string[][] Tiers =
    {
        new[] { "#FFC21F", "#FFDD55", "#FFF7D1" },
        new[] { "#FF7A1A", "#FFB01F", "#FFF1C2" },
        new[] { "#FF3B30", "#FF7A45", "#FFE0B0" },
        new[] { "#FF2D6F", "#FF6FA0", "#FFE0EC" },
        new[] { "#2F8CFF", "#4FD0FF", "#E0F7FF" },
        new[] { "#10B981", "#4EE6B0", "#E0FFF2" },
        new[] { "#9B4DFF", "#D070FF", "#F4E1FF" },
        new[] { "#E0A100", "#FFD35A", "#FFFBE6" },
        new[] { "#FF2D6F", "#FFC21F", "#25F4EE" }
    };

    private static readonly string[] Grey = { "#8A8B99", "#A9AAB6", "#D5D6DE" };


}
