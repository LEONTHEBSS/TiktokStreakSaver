namespace TiktokStreakSaver.Views.Stickers;

/// <summary>
/// Draws a sticker on a transparent background. Used for both the animated preview and the PNG export.
/// All artwork is original vector geometry.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public sealed class StickerDrawable : IDrawable
{
    private const float Size = 512f;

    public StickerDesign Design { get; set; } = new();

    public int? Streak { get; set; }

    /// <summary>Animation position in radians. Zero gives the resting pose used for export.</summary>
    public float Phase { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var side = Math.Min(dirtyRect.Width, dirtyRect.Height);
        if (side <= 0) return;

        canvas.SaveState();
        canvas.Antialias = true;

        // Everything below is laid out on a fixed 512x512 board.
        canvas.Translate(dirtyRect.Center.X - side / 2, dirtyRect.Center.Y - side / 2);
        canvas.Scale(side / Size, side / Size);

        var fill = Color.FromArgb(Design.ShapeColor);
        var accent = Color.FromArgb(Design.AccentColor);

        DrawShape(canvas, fill, accent);
        DrawSparks(canvas, accent);
        DrawLabels(canvas);

        canvas.RestoreState();
    }

    private void DrawShape(ICanvas canvas, Color fill, Color accent)
    {
        var pulse = 1f + 0.035f * MathF.Sin(Phase);
        var sway = 12f * MathF.Sin(Phase * 2);

        canvas.SaveState();
        canvas.Translate(256, 256);
        canvas.Scale(pulse, pulse);
        canvas.Translate(-256, -256);

        var path = Design.Shape switch
        {
            StickerShape.Flame => Flame(sway),
            StickerShape.Burst => Burst(),
            StickerShape.Heart => Heart(),
            StickerShape.Hexagon => Polygon(6, 232),
            _ => Circle(226)
        };

        // White die-cut edge, then the colored body.
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 22;
        canvas.DrawPath(path);

        var gradient = new LinearGradientPaint
        {
            StartPoint = new Point(0.5, 0),
            EndPoint = new Point(0.5, 1),
            GradientStops =
            [
                new PaintGradientStop(0f, accent),
                new PaintGradientStop(0.75f, fill)
            ]
        };
        canvas.SetFillPaint(gradient, new RectF(0, 0, Size, Size));
        canvas.FillPath(path);

        if (Design.Shape == StickerShape.Flame)
        {
            // Inner tongue of the flame, flickering against the outer body.
            canvas.SaveState();
            canvas.Translate(256, 470);
            canvas.Scale(0.55f, 0.55f);
            canvas.Translate(-256, -470);
            canvas.FillColor = accent.WithAlpha(0.85f);
            canvas.FillPath(Flame(-sway * 1.5f));
            canvas.RestoreState();
        }

        canvas.RestoreState();
    }

    private void DrawSparks(ICanvas canvas, Color accent)
    {
        canvas.FillColor = accent;
        for (var i = 0; i < 6; i++)
        {
            var twinkle = 0.5f + 0.5f * MathF.Sin(Phase * 2 + i * 1.7f);
            var angle = i * MathF.Tau / 6 + 0.3f;
            canvas.FillCircle(256 + 232 * MathF.Cos(angle), 256 + 232 * MathF.Sin(angle), 4 + 8 * twinkle);
        }
    }

    private void DrawLabels(ICanvas canvas)
    {
        var text = Design.Text?.Trim() ?? string.Empty;
        var number = Design.ShowStreak && Streak is > 0 ? Streak.Value.ToString() : null;

        if (number != null)
            DrawText(canvas, number, new RectF(76, 150, 360, 170), 140);

        if (text.Length > 0)
        {
            var box = number != null ? new RectF(36, 330, 440, 100) : new RectF(36, 250, 440, 130);
            DrawText(canvas, text, box, 60);
        }
    }

    private void DrawText(ICanvas canvas, string text, RectF box, float maxSize)
    {
        // Shrink long text so it stays on one line.
        var fontSize = Math.Min(maxSize, box.Width / (Math.Max(text.Length, 1) * 0.64f));

        canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
        canvas.FontSize = fontSize;

        canvas.FontColor = Colors.Black.WithAlpha(0.55f);
        canvas.DrawString(text, box.X + 4, box.Y + 5, box.Width, box.Height,
            HorizontalAlignment.Center, VerticalAlignment.Center);

        canvas.FontColor = Color.FromArgb(Design.TextColor);
        canvas.DrawString(text, box.X, box.Y, box.Width, box.Height,
            HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    private static PathF Flame(float sway)
    {
        var path = new PathF();
        path.MoveTo(270 + sway, 30);
        path.CurveTo(290 + sway, 120, 440, 170, 440, 310);
        path.CurveTo(440, 415, 360, 482, 256, 482);
        path.CurveTo(150, 482, 72, 415, 72, 312);
        path.CurveTo(72, 240, 108, 190, 142 + sway / 2, 150);
        path.CurveTo(148, 200, 170, 225, 196, 232);
        path.CurveTo(180, 150, 220, 80, 270 + sway, 30);
        path.Close();
        return path;
    }

    private static PathF Heart()
    {
        var path = new PathF();
        path.MoveTo(256, 470);
        path.CurveTo(120, 380, 36, 290, 36, 186);
        path.CurveTo(36, 110, 94, 60, 160, 60);
        path.CurveTo(204, 60, 238, 84, 256, 122);
        path.CurveTo(274, 84, 308, 60, 352, 60);
        path.CurveTo(418, 60, 476, 110, 476, 186);
        path.CurveTo(476, 290, 392, 380, 256, 470);
        path.Close();
        return path;
    }

    private PathF Burst()
    {
        var path = new PathF();
        const int points = 28;
        for (var i = 0; i < points; i++)
        {
            var radius = i % 2 == 0 ? 236f : 192f;
            var angle = i * MathF.Tau / points + 0.08f * MathF.Sin(Phase);
            var point = new PointF(256 + radius * MathF.Cos(angle), 256 + radius * MathF.Sin(angle));
            if (i == 0) path.MoveTo(point);
            else path.LineTo(point);
        }
        path.Close();
        return path;
    }

    private static PathF Polygon(int sides, float radius)
    {
        var path = new PathF();
        for (var i = 0; i < sides; i++)
        {
            var angle = i * MathF.Tau / sides;
            var point = new PointF(256 + radius * MathF.Cos(angle), 256 + radius * MathF.Sin(angle));
            if (i == 0) path.MoveTo(point);
            else path.LineTo(point);
        }
        path.Close();
        return path;
    }

    private static PathF Circle(float radius)
    {
        var path = new PathF();
        path.AppendCircle(256, 256, radius);
        return path;
    }
}
