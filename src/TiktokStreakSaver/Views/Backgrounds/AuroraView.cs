namespace TiktokStreakSaver.Views.Backgrounds;

/// <summary>Layered aurora ribbons that twist and drift; front layers are brighter and faster.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class AuroraView : AnimatedBackground
{
    private const int Ribbons = 4;
    private const int Points = 24;

    private readonly LinearGradientPaint[] _paints = new LinearGradientPaint[Ribbons];
    private readonly Color[] _edges = new Color[Ribbons];
    private readonly float[] _top = new float[Points + 1];
    private readonly float[] _bottom = new float[Points + 1];

    protected override void OnColorsChanged()
    {
        for (int i = 0; i < Ribbons; i++)
        {
            var alpha = 0.12f + i * 0.05f;
            var first = i % 2 == 0 ? Primary : Accent;
            var second = i % 2 == 0 ? Accent : Primary;
            _paints[i] = new LinearGradientPaint
            {
                StartColor = first.WithAlpha(alpha),
                EndColor = second.WithAlpha(alpha),
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            _edges[i] = Mix(first, Colors.White, 0.25f).WithAlpha(alpha * 2.2f);
        }
    }

    protected override void Render(ICanvas canvas, float width, float height)
    {
        var bounds = new RectF(0, 0, width, height);
        for (int r = 0; r < Ribbons; r++)
        {
            var t = Time * (0.25f + r * 0.1f) + r * 1.9f;
            for (int i = 0; i <= Points; i++)
            {
                var u = (float)i / Points;
                var middle = height * (0.2f + r * 0.19f
                    + 0.09f * MathF.Sin(u * 4.2f + t)
                    + 0.04f * MathF.Sin(u * 9f - t * 1.7f));
                // Thickness passes near zero, which reads as the ribbon turning over.
                var half = height * (0.008f + 0.07f * MathF.Abs(MathF.Sin(u * 3.1f - t * 0.8f + r)));
                _top[i] = middle - half;
                _bottom[i] = middle + half;
            }

            var band = new PathF();
            var edge = new PathF();
            band.MoveTo(0, _top[0]);
            edge.MoveTo(0, _top[0]);
            for (int i = 1; i <= Points; i++)
            {
                var x = width * i / Points;
                band.LineTo(x, _top[i]);
                edge.LineTo(x, _top[i]);
            }
            for (int i = Points; i >= 0; i--)
                band.LineTo(width * i / Points, _bottom[i]);
            band.Close();

            canvas.SaveState();
            canvas.SetFillPaint(_paints[r], bounds);
            canvas.FillPath(band);
            canvas.RestoreState();

            canvas.StrokeColor = _edges[r];
            canvas.StrokeSize = 1.5f;
            canvas.DrawPath(edge);
        }
    }
}
