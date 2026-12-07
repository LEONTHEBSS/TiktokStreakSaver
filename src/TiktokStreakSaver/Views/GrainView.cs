namespace TiktokStreakSaver.Views;

/// <summary>Static film grain, drawn only when the size changes.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class GrainView : GraphicsView, IDrawable
{
    public GrainView()
    {
        InputTransparent = true;
        Drawable = this;
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var random = new Random(11);
        var count = Math.Min(2200, (int)(rect.Width * rect.Height / 160));
        for (var i = 0; i < count; i++)
        {
            canvas.FillColor = Colors.White.WithAlpha(0.025f + random.NextSingle() * 0.05f);
            canvas.FillRectangle(random.NextSingle() * rect.Width, random.NextSingle() * rect.Height, 1, 1);
        }
    }
}
