using TiktokStreakSaver.Services;
using TiktokStreakSaver.Views.Backgrounds;

namespace TiktokStreakSaver.Views.Personalize;

/// <summary>Shows the selected background effect behind page content. Starts and stops itself.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class BackgroundHost : ContentView
{
    private BackgroundEffect _effect = BackgroundEffect.None;
    private readonly ContentView _slot = new();

    public BackgroundHost()
    {
        InputTransparent = true;
        var stage = new GraphicsView { Drawable = new StageDrawable(), InputTransparent = true };
        Content = new Grid { Children = { stage, _slot, new GrainView() } };
        _ = new ViewLifetime(this, () => { stage.Invalidate(); Start(); }, Stop);
    }

    private void Start()
    {
        var scale = ThemeService.MotionScale;
        var effect = scale > 0 ? ThemeService.Background : BackgroundEffect.None;
        if (effect != _effect)
        {
            Stop();
            _effect = effect;
            View? view = effect switch
            {
                BackgroundEffect.Embers => new EmberView(),
                BackgroundEffect.Aurora => new AuroraView(),
                BackgroundEffect.Starfield => new DepthFieldView(),
                BackgroundEffect.NeonGrid => new NeonGridView(),
                BackgroundEffect.Wireframe => new WireframeView(),
                _ => null
            };
            // Embers has no self-start; the others run from their own Loaded handler.
            if (view is EmberView added) added.Loaded += (_, _) => added.Start();
            _slot.Content = view;
        }

        _slot.Opacity = scale < 1 ? 0.6 : 1;
        if (_slot.Content is EmberView embers)
        {
            embers.Start();
        }
        else if (_slot.Content is AnimatedBackground animated)
        {
            animated.Speed = scale;
            if (animated.IsLoaded) animated.Refresh();
        }
    }

    private void Stop() => (_slot.Content as EmberView)?.Stop();
}

/// <summary>Floor glow, side lights and a perspective grid, in the colours of the current concept.</summary>
internal sealed class StageDrawable : IDrawable
{
    public void Draw(ICanvas canvas, RectF r)
    {
        var a = ThemeService.Primary;
        var b = ThemeService.Accent;
        var quiet = ThemeService.Concept == Concept.LuxuryMinimal ? 0.35f : 1f;
        var real = ThemeService.Concept == Concept.Realistic3D;
        var warm = real ? Color.FromArgb("#FF6A1A") : a;
        Light(canvas, r, 0.5f, 1.05f, r.Width * 1.05f, warm.WithAlpha(0.42f * quiet));
        Light(canvas, r, 0f, 0.3f, r.Width * 0.8f, Color.FromArgb("#25F4EE").WithAlpha(real ? 0.14f : 0f));
        Light(canvas, r, 1f, 0.5f, r.Width * 0.9f, a.WithAlpha(0.24f * quiet));
        Light(canvas, r, 0.5f, 0.18f, r.Width * 0.85f, b.WithAlpha(0.2f * quiet));
        if (quiet < 1) return;

        var horizon = r.Height * 0.72f;
        canvas.StrokeSize = 1.2f;
        canvas.StrokeColor = warm.WithAlpha(0.14f);
        for (int i = -8; i <= 8; i++)
            canvas.DrawLine(r.Width / 2 + i * r.Width * 0.06f, horizon, r.Width / 2 + i * r.Width * 0.3f, r.Height);
        for (int i = 1; i <= 7; i++)
        {
            var t = i / 7f;
            var y = horizon + (r.Height - horizon) * t * t;
            canvas.StrokeColor = a.WithAlpha(0.24f * t);
            canvas.DrawLine(0, y, r.Width, y);
        }
    }

    private static void Light(ICanvas canvas, RectF r, float x, float y, float radius, Color color)
    {
        if (color.Alpha <= 0) return;
        var box = new RectF(r.Width * x - radius, r.Height * y - radius, radius * 2, radius * 2);
        canvas.SetFillPaint(new RadialGradientPaint(new[]
        {
            new PaintGradientStop(0, color), new PaintGradientStop(1, color.WithAlpha(0))
        }) { Center = new Point(0.5, 0.5), Radius = 0.5 }, box);
        canvas.FillRectangle(box);
    }
}
