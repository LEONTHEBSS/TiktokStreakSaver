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

    /// <summary>Fade and slide an element into place.</summary>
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
        element.Scale = 0.96;
        element.RotationX = 10;
        if (delayMs > 0)
            await Task.Delay(delayMs);

        await Task.WhenAll(
            element.FadeTo(1, 220, Easing.CubicOut),
            element.TranslateTo(0, 0, 220, Easing.CubicOut),
            element.ScaleTo(1, 260, Easing.CubicOut),
            element.RotateXTo(0, 300, Easing.CubicOut));
        element.RotationX = 0;

        element.Opacity = 1;
        element.TranslationY = 0;
        element.Scale = 1;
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

    /// <summary>Page titles close up their letter spacing while sweeping from the accent colour.</summary>
    private static void AnimateHeading(Layout layout)
    {
        if (!Services.ThemeService.EffectsEnabled) return;
        if (Application.Current?.Resources.TryGetValue("PageTitleLabel", out var style) != true) return;

        var title = layout.GetVisualTreeDescendants().OfType<Label>().FirstOrDefault(l => l.Style == style as Style);
        if (title == null) return;

        var from = Services.ThemeService.Accent;
        var to = Color.FromArgb("#F5F5F8");
        new Animation(v =>
        {
            title.CharacterSpacing = 8 * (1 - v);
            title.TextColor = Services.ThemeService.Mix(from, to, (float)v);
        }).Commit(title, "heading", 16, 700, Easing.CubicOut);
    }

    /// <summary>Small scale "pop" used when a selection changes.</summary>
    public static async Task PopAsync(VisualElement element)
    {
        element.Scale = 0.9;
        await element.ScaleTo(1.0, 200, Easing.SpringOut);
    }
}
