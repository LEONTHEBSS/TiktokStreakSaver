namespace TiktokStreakSaver.Views.Stickers;

public enum StickerShape
{
    Flame,
    Burst,
    Heart,
    Hexagon,
    Circle
}

/// <summary>User-composed sticker settings. Colors are stored as hex strings.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public sealed class StickerDesign
{
    public const int MaxTextLength = 24;

    public StickerShape Shape { get; set; } = StickerShape.Flame;
    public string Text { get; set; } = "Keep our streak!";
    public string ShapeColor { get; set; } = "#FF7A18";
    public string AccentColor { get; set; } = "#FFD54A";
    public string TextColor { get; set; } = "#FFFFFF";
    public bool ShowStreak { get; set; }
}
