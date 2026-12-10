namespace TiktokStreakSaver.Views;

/// <summary>Vector icon drawn from path data on a 24x24 grid.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class IconView : GraphicsView, IDrawable
{
    private static readonly Dictionary<string, string> Shapes = new()
    {
        ["flame"] = "M12,2 C13,6 18,8.5 18,14 C18,18 15.3,21 12,21 C8.7,21 6,18 6,14.5 C6,12 7.5,10 9,9 C9,11 10,12 11,12 C10.5,8 11,4.5 12,2 Z",
        ["sprout"] = "M11,21 L11,13 C6,13 3,10 3,5 C8,5 11,7 12,10 C13,7 16,5 21,5 C21,10 18,13 13,13 L13,21 Z",
        ["spark"] = "M12,2 L14.2,9.8 L22,12 L14.2,14.2 L12,22 L9.8,14.2 L2,12 L9.8,9.8 Z",
        ["bolt"] = "M13,2 L4,14 L11,14 L10,22 L20,9 L13,9 Z",
        ["diamond"] = "M6,3 L18,3 L22,9 L12,21 L2,9 Z",
        ["rocket"] = "M12,2 C16,5 17,10 15.5,16 L8.5,16 C7,10 8,5 12,2 Z M8,12 L8.5,17 L4,19 L4,17 Z M16,12 L20,17 L20,19 L15.5,17 Z M10,17.5 L14,17.5 L12,22 Z",
        ["people"] = "M8,5 C10,5 11,6.5 11,8 C11,9.5 10,11 8,11 C6,11 5,9.5 5,8 C5,6.5 6,5 8,5 Z M16,5 C18,5 19,6.5 19,8 C19,9.5 18,11 16,11 C14,11 13,9.5 13,8 C13,6.5 14,5 16,5 Z M2,19 C2,12 14,12 14,19 Z M15,13.5 C19,13 22,15 22,19 L16,19 Z",
        ["crown"] = "M3,7 L8,11 L12,4 L16,11 L21,7 L19,17 L5,17 Z M5,18.5 L19,18.5 L19,21 L5,21 Z",
        ["note"] = "M10,3 L19,5 L19,9 L12,7.5 L12,17 C12,19.5 10,21 8,21 C6,21 4,19.5 4,17.5 C4,15 7,13.5 10,14.5 Z",
        ["check"] = "M4,12.5 L6,10.5 L10,14.5 L18,6.5 L20,8.5 L10,18.5 Z",
        ["phone"] = "M7,2 L17,2 L19,4 L19,20 L17,22 L7,22 L5,20 L5,4 Z",
    };

    private string _icon = "flame";
    private Color _tint = Colors.White;

    public IconView()
    {
        Drawable = this;
        InputTransparent = true;
        WidthRequest = 24;
        HeightRequest = 24;
    }

    public string Icon
    {
        get => _icon;
        set { _icon = value; Invalidate(); }
    }

    public Color Tint
    {
        get => _tint;
        set { _tint = value; Invalidate(); }
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (!Shapes.TryGetValue(_icon, out var data)) return;

        var scale = Math.Min(dirtyRect.Width, dirtyRect.Height) / 24f;
        canvas.SaveState();
        canvas.Translate((dirtyRect.Width - 24 * scale) / 2f, (dirtyRect.Height - 24 * scale) / 2f);
        canvas.Scale(scale, scale);
        canvas.FillColor = _tint;
        canvas.FillPath(PathBuilder.Build(data));
        canvas.RestoreState();
    }
}
