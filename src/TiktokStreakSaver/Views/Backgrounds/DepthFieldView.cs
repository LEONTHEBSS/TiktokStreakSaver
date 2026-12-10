namespace TiktokStreakSaver.Views.Backgrounds;

/// <summary>3D ember starfield: glowing sparks fly out of the distance with motion trails.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class DepthFieldView : AnimatedBackground
{
    private const int Count = 90;
    private const float Near = 0.08f;

    private readonly float[] _x = new float[Count];
    private readonly float[] _y = new float[Count];
    private readonly float[] _z = new float[Count];
    private Color[] _warm = Array.Empty<Color>();
    private Color[] _cool = Array.Empty<Color>();

    public DepthFieldView()
    {
        for (int i = 0; i < Count; i++)
        {
            Spawn(i);
            _z[i] = Near + Random.Shared.NextSingle() * (1f - Near);
        }
    }

    protected override void OnColorsChanged()
    {
        _warm = Ramp(Primary, 0.95f);
        _cool = Ramp(Accent, 0.95f);
    }

    protected override void Step(float dt)
    {
        for (int i = 0; i < Count; i++)
        {
            _z[i] -= dt * 0.16f;
            if (_z[i] <= Near) Spawn(i);
        }
    }

    protected override void Render(ICanvas canvas, float width, float height)
    {
        var cx = width / 2f;
        var cy = height * 0.45f;
        var scale = Math.Max(width, height) * 0.32f;
        var roll = Time * 0.08f;
        var cos = MathF.Cos(roll);
        var sin = MathF.Sin(roll);
        canvas.StrokeLineCap = LineCap.Round;

        for (int i = 0; i < Count; i++)
        {
            var x = (_x[i] * cos - _y[i] * sin) * scale;
            var y = (_x[i] * sin + _y[i] * cos) * scale;
            var z = _z[i];
            var px = cx + x / z;
            var py = cy + y / z;
            if (px < -20 || px > width + 20 || py < -20 || py > height + 20) continue;

            var closeness = 1f - z;
            var size = 0.5f + closeness * closeness * 3.2f;
            var ramp = i % 3 == 0 ? _cool : _warm;
            var tail = z + 0.035f;

            canvas.StrokeSize = size;
            canvas.StrokeColor = ramp[Shade(closeness * 0.6f)];
            canvas.DrawLine(cx + x / tail, cy + y / tail, px, py);

            if (closeness > 0.6f)
            {
                canvas.FillColor = ramp[1];
                canvas.FillCircle(px, py, size * 3f);
            }
            canvas.FillColor = ramp[Shade(closeness * 1.3f)];
            canvas.FillCircle(px, py, size);
        }
    }

    private void Spawn(int i)
    {
        _x[i] = Random.Shared.NextSingle() * 2f - 1f;
        _y[i] = Random.Shared.NextSingle() * 2f - 1f;
        _z[i] = 1f;
    }
}
