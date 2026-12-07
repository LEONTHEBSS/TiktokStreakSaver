using System.Diagnostics;

namespace TiktokStreakSaver.Views.Backgrounds;

/// <summary>The visual-effects switch shared by the backgrounds and card entrances.</summary>
internal static class FxSettings
{
    // "ui_effects" is the key ThemeService writes; both must be on.
    public static bool Enabled =>
        Preferences.Default.Get("effects_enabled", true) && Services.ThemeService.EffectsEnabled;
}

/// <summary>
/// Base class for decorative animated backgrounds. Runs only while loaded, its page is
/// showing and the app is in the foreground. Never takes touches.
/// Colors are re-read from app resources every time the animation (re)starts.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public abstract class AnimatedBackground : GraphicsView, IDrawable
{
    protected const int Shades = 16;

    private readonly Stopwatch _clock = new();
    private IDispatcherTimer? _timer;
    private Window? _window;
    private Page? _page;
    private TimeSpan _last;
    private bool _enabled;
    private bool _pageVisible = true;

    protected AnimatedBackground()
    {
        InputTransparent = true;
        Drawable = this;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Animation speed multiplier.</summary>
    public float Speed { get; set; } = 1f;

    /// <summary>Seconds of animation played so far.</summary>
    protected float Time { get; private set; }

    protected Color Primary { get; private set; } = Colors.Transparent;

    protected Color Accent { get; private set; } = Colors.Transparent;

    /// <summary>Re-reads the effects switch and theme colors. Call after changing either while visible.</summary>
    public void Refresh()
    {
        Pause();
        Resume();
        Invalidate();
    }

    protected virtual void OnColorsChanged() { }

    /// <summary>Advance the simulation by <paramref name="dt"/> seconds.</summary>
    protected virtual void Step(float dt) { }

    protected abstract void Render(ICanvas canvas, float width, float height);

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (!_enabled || dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;
        canvas.SaveState();
        Render(canvas, dirtyRect.Width, dirtyRect.Height);
        canvas.RestoreState();
    }

    /// <summary>Precomputed alpha ramp, so drawing does not allocate a color per shape.</summary>
    protected static Color[] Ramp(Color color, float maxAlpha)
    {
        var ramp = new Color[Shades];
        for (int i = 0; i < Shades; i++)
            ramp[i] = color.WithAlpha(maxAlpha * (i + 1) / Shades);
        return ramp;
    }

    protected static int Shade(float amount) => Math.Clamp((int)(amount * Shades), 0, Shades - 1);

    protected static Color Mix(Color from, Color to, float amount) => new(
        from.Red + (to.Red - from.Red) * amount,
        from.Green + (to.Green - from.Green) * amount,
        from.Blue + (to.Blue - from.Blue) * amount);

    private static Color Resource(string key, string fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : Color.FromArgb(fallback);

    private void OnLoaded(object? sender, EventArgs e)
    {
        Detach();
        _pageVisible = true;

        Element? parent = Parent;
        while (parent != null && parent is not Page)
            parent = parent.Parent;
        _page = parent as Page;
        if (_page != null)
        {
            _page.Appearing += OnPageAppearing;
            _page.Disappearing += OnPageDisappearing;
        }

        _window = Window;
        if (_window != null)
        {
            _window.Stopped += OnHidden;
            _window.Resumed += OnShown;
        }

        Resume();
        Invalidate();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        Pause();
        Detach();
    }

    private void Detach()
    {
        if (_page != null)
        {
            _page.Appearing -= OnPageAppearing;
            _page.Disappearing -= OnPageDisappearing;
            _page = null;
        }
        if (_window != null)
        {
            _window.Stopped -= OnHidden;
            _window.Resumed -= OnShown;
            _window = null;
        }
    }

    private void OnPageAppearing(object? sender, EventArgs e)
    {
        _pageVisible = true;
        Refresh();
    }

    private void OnPageDisappearing(object? sender, EventArgs e)
    {
        _pageVisible = false;
        Pause();
    }

    private void OnShown(object? sender, EventArgs e) => Refresh();

    private void OnHidden(object? sender, EventArgs e) => Pause();

    private void Resume()
    {
        _enabled = FxSettings.Enabled;
        // A window resume (or Refresh) must not restart a background on a hidden page.
        if (!_enabled || !_pageVisible) return;

        Primary = Resource("Primary", "#FE2C55");
        Accent = Resource("Accent", "#25F4EE");
        OnColorsChanged();

        if (_timer == null)
        {
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(33);
            _timer.Tick += OnTick;
        }
        _clock.Restart();
        _last = TimeSpan.Zero;
        _timer.Start();
    }

    private void Pause()
    {
        _timer?.Stop();
        _clock.Stop();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        var dt = Math.Min((float)(now - _last).TotalSeconds, 0.1f) * Speed;
        _last = now;
        if (!IsVisible) return;
        Time += dt;
        Step(dt);
        Invalidate();
    }
}
