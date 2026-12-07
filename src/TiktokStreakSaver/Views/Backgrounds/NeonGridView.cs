namespace TiktokStreakSaver.Views.Backgrounds;

/// <summary>Retro neon sunset over a perspective grid that scrolls toward the viewer.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class NeonGridView : AnimatedBackground
{
    private const int Rows = 14;
    private const int Columns = 10;
    private const int SunStrips = 16;

    private readonly Color[] _sun = new Color[SunStrips];
    private Color[] _floor = Array.Empty<Color>();
    private Color[] _glow = Array.Empty<Color>();

    /// <summary>Horizon height as a fraction of the view.</summary>
    public float Horizon { get; set; } = 0.62f;

    protected override void OnColorsChanged()
    {
        _floor = Ramp(Accent, 0.75f);
        _glow = Ramp(Primary, 0.8f);
        for (int i = 0; i < SunStrips; i++)
            _sun[i] = Mix(Accent, Primary, (float)i / (SunStrips - 1)).WithAlpha(0.7f);
    }

    protected override void Render(ICanvas canvas, float width, float height)
    {
        var horizon = height * Horizon;
        var floor = height - horizon;
        var center = width / 2f;

        // Sun: horizontal slices of a half disc, with gaps that widen toward the horizon.
        var radius = Math.Min(width * 0.3f, horizon * 0.5f) * (1f + 0.015f * MathF.Sin(Time * 1.6f));
        var strip = radius / SunStrips;
        for (int i = 0; i < SunStrips; i++)
        {
            var up = radius - i * strip;
            var half = MathF.Sqrt(Math.Max(0f, radius * radius - (up - strip / 2f) * (up - strip / 2f)));
            var gap = strip * 0.65f * i / SunStrips;
            canvas.FillColor = _sun[i];
            canvas.FillRectangle(center - half, horizon - up, half * 2f, strip - gap);
        }

        // Columns converge on the vanishing point.
        canvas.StrokeSize = 1f;
        canvas.StrokeColor = _floor[7];
        for (int i = -Columns; i <= Columns; i++)
            canvas.DrawLine(center + i * width * 0.012f, horizon, center + i * width * 0.24f, height);

        // Rows: screen y is proportional to 1/depth.
        var scroll = Time * 1.4f % 1f;
        for (int i = 0; i < Rows; i++)
        {
            var depth = i + 1f - scroll;
            var near = Math.Min(1f / depth, 1.4f);
            var y = horizon + floor * near;
            if (y > height) continue;
            canvas.StrokeSize = 0.6f + near * 2.2f;
            canvas.StrokeColor = _floor[Shade(0.2f + near * 1.5f)];
            canvas.DrawLine(0, y, width, y);
        }

        // Horizon: stacked strokes read as a glow without any blur.
        canvas.StrokeSize = 12f;
        canvas.StrokeColor = _glow[1];
        canvas.DrawLine(0, horizon, width, horizon);
        canvas.StrokeSize = 5f;
        canvas.StrokeColor = _glow[5];
        canvas.DrawLine(0, horizon, width, horizon);
        canvas.StrokeSize = 1.5f;
        canvas.StrokeColor = _glow[Shades - 1];
        canvas.DrawLine(0, horizon, width, horizon);
    }
}
