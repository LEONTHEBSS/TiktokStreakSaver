using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views;

/// <summary>
/// Dispatcher timer for visual effects. Pauses while the window is in the background.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public sealed class FxTimer
{
    private readonly VisualElement _owner;
    private readonly TimeSpan _interval;
    private readonly Action _tick;
    private IDispatcherTimer? _timer;
    private Window? _window;

    public FxTimer(VisualElement owner, int intervalMs, Action tick)
    {
        _owner = owner;
        _interval = TimeSpan.FromMilliseconds(intervalMs);
        _tick = tick;
    }

    public void Start()
    {
        if (_timer == null)
        {
            _timer = _owner.Dispatcher.CreateTimer();
            _timer.Interval = _interval;
            _timer.Tick += (_, _) => _tick();
        }

        Unhook();
        _window = _owner.Window ?? Application.Current?.Windows.FirstOrDefault();
        if (_window != null)
        {
            _window.Stopped += OnStopped;
            _window.Resumed += OnResumed;
        }
        _timer.Start();
    }

    public void Stop()
    {
        Unhook();
        _timer?.Stop();
    }

    private void Unhook()
    {
        if (_window == null) return;
        _window.Stopped -= OnStopped;
        _window.Resumed -= OnResumed;
        _window = null;
    }

    private void OnStopped(object? sender, EventArgs e) => _timer?.Stop();

    private void OnResumed(object? sender, EventArgs e) => _timer?.Start();
}

/// <summary>Floating ember particles drawn behind page content.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class EmberView : GraphicsView, IDrawable
{
    private const int Count = 26;
    private readonly float[] _x = new float[Count];
    private readonly float[] _y = new float[Count];
    private readonly float[] _radius = new float[Count];
    private readonly float[] _speed = new float[Count];
    private readonly FxTimer _timer;
    private Color _color = Colors.Transparent;

    public EmberView()
    {
        InputTransparent = true;
        Drawable = this;
        for (int i = 0; i < Count; i++)
        {
            _x[i] = Random.Shared.NextSingle();
            _y[i] = Random.Shared.NextSingle();
            _radius[i] = 0.8f + Random.Shared.NextSingle() * 2f;
            _speed[i] = 0.0008f + Random.Shared.NextSingle() * 0.0022f;
        }
        _timer = new FxTimer(this, 40, Step);
    }

    public void Start()
    {
        IsVisible = ThemeService.EffectsEnabled;
        if (!IsVisible)
        {
            _timer.Stop();
            return;
        }
        _color = ThemeService.Primary;
        _timer.Start();
    }

    public void Stop() => _timer.Stop();

    private void Step()
    {
        for (int i = 0; i < Count; i++)
        {
            _y[i] -= _speed[i];
            _x[i] += MathF.Sin(_y[i] * 24f + i) * 0.0007f;
            if (_y[i] < 0)
            {
                _y[i] = 1;
                _x[i] = Random.Shared.NextSingle();
            }
        }
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        for (int i = 0; i < Count; i++)
        {
            canvas.FillColor = _color.WithAlpha(0.15f + _y[i] * 0.6f);
            canvas.FillCircle(_x[i] * dirtyRect.Width, _y[i] * dirtyRect.Height, _radius[i]);
        }
    }
}

/// <summary>One-shot confetti burst. Hidden while idle.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class ConfettiView : GraphicsView, IDrawable
{
    private const int Count = 60;
    private const int FrameCount = 50;
    private readonly (float Vx, float Vy, float Spin)[] _pieces = new (float, float, float)[Count];
    private readonly FxTimer _timer;
    private Color[] _colors = { Colors.White };
    private int _step;

    public ConfettiView()
    {
        InputTransparent = true;
        IsVisible = false;
        Drawable = this;
        _timer = new FxTimer(this, 30, Step);
    }

    public void Burst()
    {
        if (!ThemeService.EffectsEnabled) return;
        _colors = new[] { ThemeService.Primary, ThemeService.Accent, Colors.White, Color.FromArgb("#FFD166") };
        for (int i = 0; i < Count; i++)
        {
            _pieces[i] = (Random.Shared.NextSingle() * 10f - 5f,
                          -(4f + Random.Shared.NextSingle() * 11f),
                          Random.Shared.NextSingle() * 30f - 15f);
        }
        _step = 0;
        IsVisible = true;
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        IsVisible = false;
    }

    private void Step()
    {
        if (++_step >= FrameCount)
            Stop();
        else
            Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var alpha = 1f - (float)_step / FrameCount;
        for (int i = 0; i < Count; i++)
        {
            var piece = _pieces[i];
            var x = dirtyRect.Width / 2f + piece.Vx * _step;
            var y = dirtyRect.Height * 0.55f + piece.Vy * _step + 0.22f * _step * _step;
            canvas.SaveState();
            canvas.Translate(x, y);
            canvas.Rotate(piece.Spin * _step);
            canvas.FillColor = _colors[i % _colors.Length].WithAlpha(alpha);
            canvas.FillRoundedRectangle(-4, -6, 8, 12, 2);
            canvas.RestoreState();
        }
    }
}

/// <summary>
/// Living fire with two counter-rotating gradient rings and the current streak count.
/// The rings are drawn once and rotated as views.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class FlameOrbView : Grid
{
    private readonly GraphicsView _outer;
    private readonly GraphicsView _inner;
    private readonly FireView _flame;
    private readonly Label _number;
    private readonly FxTimer _timer;
    private double _phase;

    public FlameOrbView()
    {
        WidthRequest = 210;
        HeightRequest = 210;
        HorizontalOptions = LayoutOptions.Center;

        _outer = new GraphicsView { Drawable = new RingDrawable(10f, 1f), InputTransparent = true };
        _inner = new GraphicsView { Drawable = new RingDrawable(6f, 0.45f), InputTransparent = true, Margin = new Thickness(20) };
        _flame = new FireView { WidthRequest = 96, HeightRequest = 104, HorizontalOptions = LayoutOptions.Center };
        _number = new Label { Text = "0", FontSize = 34, FontFamily = "InterBold", HorizontalOptions = LayoutOptions.Center };
        var caption = new Label { Text = "days in a row", FontSize = 12, Opacity = 0.65, HorizontalOptions = LayoutOptions.Center };

        Children.Add(_outer);
        Children.Add(_inner);
        Children.Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Children = { _flame, _number, caption }
        });

        _timer = new FxTimer(this, 33, Step);
    }

    public void SetStreak(int days)
    {
        _flame.Lit = days > 0;
        Motion.CountTo(_number, days);
    }

    public void Start()
    {
        Motion.ResetCount(_number);
        _outer.Invalidate();
        _inner.Invalidate();
        _flame.Start();
        if (ThemeService.EffectsEnabled)
            _timer.Start();
        else
            _timer.Stop();
    }

    public void Stop()
    {
        _timer.Stop();
        _flame.Stop();
    }

    private void Step()
    {
        _phase += 0.033;
        _outer.Rotation = _phase * 90 % 360;
        _inner.Rotation = -(_phase * 60 % 360);
    }

    private sealed class RingDrawable : IDrawable
    {
        private readonly float _width;
        private readonly float _alpha;

        public RingDrawable(float width, float alpha)
        {
            _width = width;
            _alpha = alpha;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            const int segments = 48;
            var size = Math.Min(dirtyRect.Width, dirtyRect.Height) - _width;
            var x = (dirtyRect.Width - size) / 2f;
            var y = (dirtyRect.Height - size) / 2f;
            var a = ThemeService.Primary;
            var b = ThemeService.Accent;
            canvas.StrokeSize = _width;

            for (int i = 0; i < segments; i++)
            {
                var t = (float)i / segments;
                // primary -> accent -> fading tail -> primary
                var color = t < 0.4f ? ThemeService.Mix(a, b, t / 0.4f).WithAlpha(_alpha)
                    : t < 0.75f ? b.WithAlpha(_alpha * (1f - (t - 0.4f) / 0.35f))
                    : a.WithAlpha(_alpha * (t - 0.75f) / 0.25f);
                canvas.StrokeColor = color;
                var start = t * 360f;
                canvas.DrawArc(x, y, size, size, start, start + 360f / segments + 0.8f, false, false);
            }
        }
    }
}

/// <summary>Successful messages per day, oldest first.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class BarChartDrawable : IDrawable
{
    public int[] Values { get; set; } = Array.Empty<int>();
    public string[] Labels { get; set; } = Array.Empty<string>();
    public float Grow { get; set; } = 1f;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Values.Length == 0) return;

        var max = Math.Max(1, Values.Max());
        var slot = dirtyRect.Width / Values.Length;
        var barWidth = slot * 0.62f;
        var area = dirtyRect.Height - 36f;
        canvas.Font = Microsoft.Maui.Graphics.Font.Default;
        canvas.FontSize = 11;

        for (int i = 0; i < Values.Length; i++)
        {
            var x = i * slot + (slot - barWidth) / 2f;
            var height = Values[i] == 0 ? 4f : Math.Max(8f, area * Values[i] / max * Grow);
            var bar = new RectF(x, 18f + area - height, barWidth, height);

            if (Values[i] == 0)
            {
                canvas.FillColor = Color.FromArgb("#262633");
            }
            else
            {
                canvas.SetFillPaint(new LinearGradientPaint
                {
                    StartColor = ThemeService.Accent,
                    EndColor = ThemeService.Primary,
                    StartPoint = new Point(0.5, 0),
                    EndPoint = new Point(0.5, 1)
                }, bar);
            }
            canvas.FillRoundedRectangle(bar, 6);

            canvas.FontColor = Color.FromArgb("#A6A7B5");
            canvas.DrawString(Values[i].ToString(), i * slot, bar.Y - 17f, slot, 15f,
                HorizontalAlignment.Center, VerticalAlignment.Center);
            if (i < Labels.Length)
            {
                canvas.DrawString(Labels[i], i * slot, dirtyRect.Height - 15f, slot, 15f,
                    HorizontalAlignment.Center, VerticalAlignment.Center);
            }
        }
    }
}

/// <summary>28 day grid, 7 per row, oldest first. Today is outlined.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class HeatmapDrawable : IDrawable
{
    public int[] Values { get; set; } = Array.Empty<int>();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Values.Length == 0) return;

        const int columns = 7;
        const float gap = 6f;
        var rows = (Values.Length + columns - 1) / columns;
        var width = (dirtyRect.Width - gap * (columns - 1)) / columns;
        var height = (dirtyRect.Height - gap * (rows - 1)) / rows;
        var max = Math.Max(1, Values.Max());

        for (int i = 0; i < Values.Length; i++)
        {
            var x = i % columns * (width + gap);
            var y = i / columns * (height + gap);
            canvas.FillColor = Values[i] == 0
                ? Color.FromArgb("#1E1E29")
                : ThemeService.Accent.WithAlpha(0.35f + 0.65f * Values[i] / max);
            canvas.FillRoundedRectangle(x, y, width, height, 8);

            if (i == Values.Length - 1)
            {
                canvas.StrokeColor = Colors.White;
                canvas.StrokeSize = 1.5f;
                canvas.DrawRoundedRectangle(x + 1, y + 1, width - 2, height - 2, 7);
            }
        }
    }
}
