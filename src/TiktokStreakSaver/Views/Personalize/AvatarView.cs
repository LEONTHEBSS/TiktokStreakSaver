using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views.Personalize;

/// <summary>
/// Round avatar inside the selected frame. The frame is drawn once and then animated as a view.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class AvatarView : Grid
{
    private readonly FrameDrawable _drawable = new();
    private readonly GraphicsView _frame;
    private readonly Border _holder;
    private readonly Image _photo;
    private readonly IconView _placeholder;
    private readonly FxTimer _timer;
    private double _phase;

    public AvatarView()
    {
        _frame = new GraphicsView { Drawable = _drawable, InputTransparent = true };
        _photo = new Image { Aspect = Aspect.AspectFill, IsVisible = false };
        _placeholder = new IconView
        {
            Icon = "note",
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        _holder = new Border
        {
            StrokeThickness = 0,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Content = new Grid { Children = { _placeholder, _photo } }
        };

        Children.Add(_frame);
        Children.Add(_holder);
        Size = 96;

        _timer = new FxTimer(this, 33, Step);
        _ = new ViewLifetime(this, Start, _timer.Stop);
    }

    /// <summary>Outer diameter including the frame.</summary>
    public double Size
    {
        get => WidthRequest;
        set
        {
            WidthRequest = value;
            HeightRequest = value;
            var inner = value * 0.76;
            _holder.WidthRequest = inner;
            _holder.HeightRequest = inner;
            _holder.StrokeShape = new RoundRectangle { CornerRadius = inner / 2 };
            _placeholder.WidthRequest = inner * 0.46;
            _placeholder.HeightRequest = inner * 0.46;
        }
    }

    public ImageSource? Source
    {
        get => _photo.Source;
        set
        {
            _photo.Source = value;
            _photo.IsVisible = value != null;
            _placeholder.IsVisible = value == null;
        }
    }

    private void Start()
    {
        _timer.Stop();
        _phase = 0;
        _frame.Rotation = 0;
        _frame.Scale = 1;
        _frame.Opacity = 1;

        var style = ThemeService.Frame;
        _drawable.Style = style;
        _holder.BackgroundColor =
            Application.Current?.Resources.TryGetValue("SurfaceRaised", out var value) == true && value is Color color
                ? color
                : Color.FromArgb("#22222D");
        _frame.Invalidate();

        if (style is not (AvatarFrame.None or AvatarFrame.Ring) && ThemeService.MotionScale > 0)
            _timer.Start();
    }

    private void Step()
    {
        var scale = ThemeService.MotionScale;
        _phase += 0.033 * scale;
        switch (ThemeService.Frame)
        {
            case AvatarFrame.Spin:
                _frame.Rotation = _phase * 120 % 360;
                break;
            case AvatarFrame.Orbit:
                _frame.Rotation = _phase * 70 % 360;
                break;
            case AvatarFrame.Pulse:
                var wave = (Math.Sin(_phase * 3) + 1) / 2;
                _frame.Scale = 1 - 0.08 * scale * (1 - wave);
                _frame.Opacity = 1 - 0.45 * scale * (1 - wave);
                break;
        }
    }

    private sealed class FrameDrawable : IDrawable
    {
        public AvatarFrame Style { get; set; }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (Style == AvatarFrame.None) return;

            var diameter = Math.Min(dirtyRect.Width, dirtyRect.Height);
            var width = diameter * 0.055f;
            var size = diameter - width * 2.2f;
            var x = (dirtyRect.Width - size) / 2f;
            var y = (dirtyRect.Height - size) / 2f;
            var primary = ThemeService.Primary;
            var accent = ThemeService.Accent;
            canvas.StrokeSize = Style == AvatarFrame.Orbit ? width * 0.4f : width;

            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                var t = (float)i / segments;
                // Blend there and back so the ring has no seam; Spin leaves a fading tail.
                var color = ThemeService.Mix(primary, accent, 1f - MathF.Abs(1f - 2f * t));
                if (Style == AvatarFrame.Spin) color = color.WithAlpha(t);
                if (Style == AvatarFrame.Orbit) color = color.WithAlpha(0.45f);
                canvas.StrokeColor = color;
                var start = t * 360f;
                canvas.DrawArc(x, y, size, size, start, start + 360f / segments + 0.8f, false, false);
            }

            if (Style != AvatarFrame.Orbit) return;
            for (int i = 0; i < 3; i++)
            {
                var angle = i * MathF.Tau / 3f;
                canvas.FillColor = i == 0 ? primary : accent;
                canvas.FillCircle(
                    dirtyRect.Center.X + MathF.Cos(angle) * size / 2f,
                    dirtyRect.Center.Y + MathF.Sin(angle) * size / 2f,
                    width * (1f - i * 0.18f));
            }
        }
    }
}
