namespace TiktokStreakSaver.Views;

/// <summary>
/// Shared UI motion: only opacity, translation and scale are animated.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class Motion
{
    /// <summary>Attached property that gives a button a press response.</summary>
    public static readonly BindableProperty PressProperty =
        BindableProperty.CreateAttached("Press", typeof(bool), typeof(Motion), false,
            propertyChanged: OnPressChanged);

    public static bool GetPress(BindableObject view) => (bool)view.GetValue(PressProperty);

    public static void SetPress(BindableObject view, bool value) => view.SetValue(PressProperty, value);

    private static void OnPressChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is Switch toggle)
        {
            toggle.Toggled -= OnToggled;
            if (newValue is true) toggle.Toggled += OnToggled;
            return;
        }
        if (bindable is not Button button) return;
        button.Pressed -= OnPressed;
        button.Released -= OnReleased;
        if (newValue is true)
        {
            button.Pressed += OnPressed;
            button.Released += OnReleased;
        }
    }

    private static void OnToggled(object? sender, ToggledEventArgs e)
    {
        if (sender is VisualElement { IsLoaded: true } element && Services.ThemeService.EffectsEnabled)
            _ = PopAsync(element);
    }

    private static void OnPressed(object? sender, EventArgs e)
    {
        if (sender is VisualElement element && Services.ThemeService.EffectsEnabled)
            _ = element.ScaleTo(0.95, 90, Easing.CubicOut);
    }

    private static void OnReleased(object? sender, EventArgs e)
    {
        if (sender is VisualElement element)
            _ = element.ScaleTo(1.0, 260, Easing.SpringOut);
    }

    private sealed class Counter
    {
        public int? Target;
        public IDispatcherTimer? Timer;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Label, Counter> Counters = new();

    /// <summary>Count a label up to a value. Repeated calls with the same value do nothing.</summary>
    public static void CountTo(Label label, int value, string suffix = "")
    {
        var counter = Counters.GetOrCreateValue(label);
        if (counter.Target == value) return;
        counter.Target = value;
        counter.Timer?.Stop();

        if (!Services.ThemeService.EffectsEnabled || value <= 0)
        {
            label.Text = value + suffix;
            return;
        }

        const int frames = 24;
        int frame = 0;
        label.Text = "0" + suffix;
        var timer = counter.Timer = label.Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(35);
        timer.Tick += (_, _) =>
        {
            var left = 1 - (double)++frame / frames;
            label.Text = (int)Math.Round(value * (1 - left * left * left)) + suffix;
            if (frame >= frames) timer.Stop();
        };
        timer.Start();
    }

    /// <summary>Forget the last counted value so the next call animates again.</summary>
    public static void ResetCount(Label label)
    {
        if (!Counters.TryGetValue(label, out var counter)) return;
        counter.Timer?.Stop();
        counter.Target = null;
    }

    /// <summary>Fade and slide an element into place; cards also burn in from their lower edge.</summary>
    public static async Task EnterAsync(VisualElement element, double offsetY = 14, int delayMs = 0)
    {
        if (!Services.ThemeService.EffectsEnabled)
        {
            element.Opacity = 1;
            element.TranslationY = 0;
            return;
        }

        element.Opacity = 0;
        element.TranslationY = offsetY;
        element.Scale = 0.94;
        if (delayMs > 0)
            await Task.Delay(delayMs);

        if (element is Border card) Burn(card);
        else if (element is Layout group)
            foreach (var inner in group.Children.OfType<Border>()) Burn(inner);

        await Task.WhenAll(
            element.FadeTo(1, 260, Easing.CubicOut),
            element.TranslateTo(0, 0, 380, Easing.CubicOut),
            element.ScaleTo(1, 420, Easing.SpringOut));

        element.Opacity = 1;
        element.TranslationY = 0;
        element.Scale = 1;
    }

    /// <summary>A flame front climbs the outline of a card, then the card keeps its own outline.</summary>
    public static void Burn(Border card, Color? tone = null)
    {
        if (!Services.ThemeService.EffectsEnabled || card.AnimationIsRunning("burn")) return;
        var flame = tone ?? Color.FromArgb("#FF7A1A");
        var stroke = card.Stroke;
        var width = card.StrokeThickness;
        var brush = new LinearGradientBrush { StartPoint = new Point(0.5, 1), EndPoint = new Point(0.5, 0) };
        var stops = new[] { Colors.Transparent, flame, Color.FromArgb("#FFF3D0"), Colors.Transparent }
            .Select(c => new GradientStop(c, 0)).ToArray();
        foreach (var stop in stops) brush.GradientStops.Add(stop);
        card.Stroke = brush;
        card.StrokeThickness = 3;
        new Animation(v =>
        {
            var front = (float)v * 1.35f;
            stops[0].Offset = Math.Clamp(front - 0.55f, 0, 1);
            stops[1].Offset = Math.Clamp(front - 0.2f, 0, 1);
            stops[2].Offset = Math.Clamp(front, 0, 1);
            stops[3].Offset = Math.Clamp(front + 0.04f, 0, 1);
        }).Commit(card, "burn", 16, 1100, Easing.CubicInOut, (_, _) =>
        {
            // Clearing first hands the properties back to the style (and its DynamicResources).
            card.ClearValue(Border.StrokeProperty);
            card.ClearValue(Border.StrokeThicknessProperty);
            if (card.Stroke == null) card.Stroke = stroke;
            if (card.StrokeThickness != width) card.StrokeThickness = width;
        });
    }

    /// <summary>Headline letters ignite in reading order.</summary>
    public static void Kindle(Label label)
    {
        var text = label.Text;
        if (!Services.ThemeService.EffectsEnabled || string.IsNullOrEmpty(text) || text.Length > 40) return;

        var final = Color.FromArgb("#FFF6EC");
        var unlit = Color.FromArgb("#33FFFFFF");
        var hot = Color.FromArgb("#FFC24A");
        var coal = Color.FromArgb("#FF3D1F");
        var formatted = new FormattedString();
        // Surrogate pairs (emoji in a name) must stay together.
        var letters = System.Globalization.StringInfo.GetTextElementEnumerator(text);
        while (letters.MoveNext())
            formatted.Spans.Add(new Span
            {
                Text = letters.GetTextElement(), TextColor = unlit,
                FontFamily = label.FontFamily, FontSize = label.FontSize
            });
        label.FormattedText = formatted;

        var count = formatted.Spans.Count;
        new Animation(v =>
        {
            for (int i = 0; i < count; i++)
            {
                var t = (float)Math.Clamp(v * 2.2 - i * 1.2 / count, 0, 1);
                formatted.Spans[i].TextColor = t <= 0 ? unlit
                    : t < 0.25f ? hot
                    : t < 0.55f ? Services.ThemeService.Mix(hot, coal, (t - 0.25f) / 0.3f)
                    : Services.ThemeService.Mix(coal, final, (t - 0.55f) / 0.45f);
            }
        }).Commit(label, "kindle", 33, 1500, Easing.Linear, (_, _) =>
        {
            if (!ReferenceEquals(label.FormattedText, formatted)) return;
            label.FormattedText = null;
            label.Text = text;
        });
    }

    /// <summary>Cascade the visible children of a layout into view (300ms in total at most).</summary>
    public static Task StaggerAsync(Layout layout)
    {
        AnimateHeading(layout);
        return Task.WhenAll(layout.Children
            .OfType<VisualElement>()
            .Where(child => child.IsVisible)
            .Select((child, index) => EnterAsync(child, 22, Math.Min(index, 5) * 45))
            .ToList());
    }

    private static void AnimateHeading(Layout layout)
    {
        if (Application.Current?.Resources.TryGetValue("PageTitleLabel", out var style) != true) return;
        var title = layout.GetVisualTreeDescendants().OfType<Label>().FirstOrDefault(l => l.Style == style as Style);
        if (title != null) Kindle(title);
    }

    /// <summary>Small scale "pop" used when a selection changes.</summary>
    public static async Task PopAsync(VisualElement element)
    {
        element.Scale = 0.9;
        await element.ScaleTo(1.0, 200, Easing.SpringOut);
    }
}
