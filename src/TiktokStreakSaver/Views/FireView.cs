using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views;

/// <summary>
/// Living fire: layered flame tongues that sway on layered sine noise, plus rising sparks.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class FireView : GraphicsView, IDrawable
{
    private const int Count = 28;
    private readonly float[] _x = new float[Count];
    private readonly float[] _life = new float[Count];
    private readonly float[] _speed = new float[Count];
    private readonly FxTimer _timer;
    private float _time;
    private bool _lit = true;

    public FireView()
    {
        Drawable = this;
        InputTransparent = true;
        for (int i = 0; i < Count; i++)
        {
            Respawn(i);
            _life[i] = Random.Shared.NextSingle();
        }
        _timer = new FxTimer(this, 33, Advance);
    }

    /// <summary>An unlit fire is drawn dim (no active streak).</summary>
    public bool Lit
    {
        get => _lit;
        set
        {
            if (_lit == value) return;
            _lit = value;
            Invalidate();
        }
    }

    /// <summary>Animates when effects are on, otherwise shows a still flame.</summary>
    public void Start()
    {
        if (ThemeService.EffectsEnabled)
            _timer.Start();
        else
            _timer.Stop();
        Invalidate();
    }

    public void Stop() => _timer.Stop();

    private void Respawn(int i)
    {
        _x[i] = Random.Shared.NextSingle() - 0.5f;
        _life[i] = 0;
        _speed[i] = 0.012f + Random.Shared.NextSingle() * 0.025f;
    }

    private void Advance()
    {
        _time += 0.033f;
        for (int i = 0; i < Count; i++)
        {
            _life[i] += _speed[i];
            if (_life[i] >= 1) Respawn(i);
        }
        Invalidate();
    }

    private float Noise(float seed) =>
        MathF.Sin(_time * 7.3f + seed) * 0.5f +
        MathF.Sin(_time * 11.9f + seed * 2.1f) * 0.3f +
        MathF.Sin(_time * 3.1f + seed * 4.7f) * 0.2f;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var w = dirtyRect.Width;
        var h = dirtyRect.Height;
        var cx = w / 2f;
        var baseY = h * 0.9f;
        var alpha = _lit ? 1f : 0.3f;

        // Soft heat glow.
        for (int i = 4; i >= 1; i--)
        {
            canvas.FillColor = Color.FromArgb("#FF6A00").WithAlpha(0.035f * alpha);
            canvas.FillCircle(cx, baseY - h * 0.25f, w * 0.12f * i * (1f + Noise(i) * 0.04f));
        }

        Tongue(canvas, cx - w * 0.12f, baseY, w * 0.16f, h * 0.52f, 1.7f, Color.FromArgb("#E8330F").WithAlpha(0.8f * alpha));
        Tongue(canvas, cx + w * 0.13f, baseY, w * 0.15f, h * 0.46f, 4.2f, Color.FromArgb("#E8330F").WithAlpha(0.8f * alpha));
        Tongue(canvas, cx, baseY, w * 0.28f, h * 0.82f, 0.3f, Color.FromArgb("#FF4D12").WithAlpha(0.92f * alpha));
        Tongue(canvas, cx, baseY, w * 0.2f, h * 0.62f, 2.6f, Color.FromArgb("#FF9A0A").WithAlpha(alpha));
        Tongue(canvas, cx, baseY, w * 0.13f, h * 0.43f, 5.1f, Color.FromArgb("#FFD84A").WithAlpha(alpha));
        Tongue(canvas, cx, baseY, w * 0.07f, h * 0.24f, 3.4f, Color.FromArgb("#FFF6C8").WithAlpha(alpha));

        if (!_lit) return;

        for (int i = 0; i < Count; i++)
        {
            var life = _life[i];
            var x = cx + _x[i] * w * 0.55f * (1f - life * 0.5f) + MathF.Sin(life * 9f + i) * w * 0.04f;
            var y = baseY - h * 0.12f - life * h * 0.8f;
            canvas.FillColor = ThemeService.Mix(Color.FromArgb("#FFE27A"), Color.FromArgb("#FF3B12"), life)
                .WithAlpha(1f - life);
            canvas.FillCircle(x, y, Math.Max(0.6f, w * 0.022f * (1f - life)));
        }
    }

    private void Tongue(ICanvas canvas, float cx, float baseY, float half, float height, float seed, Color color)
    {
        var tall = height * (1f + Noise(seed) * 0.12f);
        var tipX = cx + Noise(seed + 9f) * half * 0.55f;
        var tipY = baseY - tall;
        var bulge = Noise(seed + 17f) * half * 0.22f;
        var side = baseY - half * 0.7f;

        var path = new PathF();
        path.MoveTo(cx - half, side);
        path.CurveTo(cx - half * 1.1f + bulge, baseY - tall * 0.5f, tipX - half * 0.1f - bulge, tipY + tall * 0.3f, tipX, tipY);
        path.CurveTo(tipX + half * 0.2f + bulge, tipY + tall * 0.36f, cx + half * 1.1f + bulge, baseY - tall * 0.42f, cx + half, side);
        path.CurveTo(cx + half, baseY + half * 0.2f, cx - half, baseY + half * 0.2f, cx - half, side);
        path.Close();

        canvas.FillColor = color;
        canvas.FillPath(path);
    }
}
