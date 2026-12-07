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

        var flame = new GraphicsView
        {
            Drawable = new FlameDrawable(tier, value > 0, pending),
            WidthRequest = size, HeightRequest = size * 1.2,
            HorizontalOptions = LayoutOptions.Center, InputTransparent = true, AnchorY = 1
        };
        var number = new Label { FontFamily = "InterBold", FontSize = 14, HorizontalOptions = LayoutOptions.Center };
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

        Loaded += (_, _) =>
        {
            if (pending || value <= 0 || !Services.ThemeService.EffectsEnabled) return;
            var amount = 0.04 + tier * 0.01;
            new Animation(v =>
            {
                var wave = Math.Sin(v * Math.PI * 2);
                flame.ScaleY = 1 + wave * amount;
                flame.ScaleX = 1 - wave * amount * 0.5;
            }).Commit(flame, "flicker", 33, (uint)(1300 - tier * 70), repeat: () => true);
        };
        Unloaded += (_, _) => flame.AbortAnimation("flicker");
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

    private sealed class FlameDrawable(int tier, bool lit, bool pending) : IDrawable
    {
        private static readonly PathF Outer = Path("M52 2C58 28 90 42 90 76C90 101 72 118 50 118C28 118 10 101 10 77C10 60 19 48 28 40C28 52 33 58 39 60C33 38 40 17 52 2Z");
        private static readonly PathF Middle = Path("M52 44C56 62 74 71 74 89C74 104 63 114 50 114C37 114 26 105 26 91C26 79 33 72 39 65C40 73 43 76 47 77C45 64 47 53 52 44Z");
        private static readonly PathF Core = Path("M50 76C53 87 63 92 63 102C63 110 57 115 50 115C43 115 37 110 37 103C37 93 46 88 50 76Z");

        private static PathF Path(string data) => Microsoft.Maui.Graphics.PathBuilder.Build(data);

        public void Draw(ICanvas canvas, RectF rect)
        {
            var colors = (pending ? Grey : Tiers[tier]).Select(Color.FromArgb).ToArray();
            canvas.Scale(rect.Width / 100f, rect.Height / 120f);
            canvas.Alpha = lit ? 1f : 0.3f;
            canvas.FillColor = colors[0];
            canvas.FillPath(Outer);
            canvas.FillColor = colors[1];
            canvas.FillPath(Middle);
            canvas.FillColor = colors[2];
            canvas.FillPath(Core);
        }
    }
}
