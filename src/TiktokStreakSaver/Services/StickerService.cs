using System.Text.Json;
using System.Text.Json.Serialization;
using TiktokStreakSaver.Views.Stickers;

namespace TiktokStreakSaver.Services;

/// <summary>Persists the sticker design and renders it to PNG. Sharing is always user-initiated.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public sealed class StickerService
{
    private const int ExportSize = 512;
    private const string FileName = "streak-sticker.png";

    private static string StickerDirectory => Path.Combine(FileSystem.AppDataDirectory, "stickers");
    private static string DesignPath => Path.Combine(StickerDirectory, "design.json");

    public StickerDesign LoadDesign()
    {
        try
        {
            if (File.Exists(DesignPath))
            {
                var design = JsonSerializer.Deserialize(
                    File.ReadAllText(DesignPath), StickerJsonContext.Default.StickerDesign);
                if (design != null && IsValid(design))
                    return design;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[StreakSaver] Sticker design load failed: {ex.Message}");
        }

        return new StickerDesign();
    }

    /// <summary>Saves the design and its PNG to app data and returns the PNG path.</summary>
    public async Task<string> SaveAsync(StickerDesign design, int? streak)
    {
        Directory.CreateDirectory(StickerDirectory);

        await File.WriteAllTextAsync(DesignPath,
            JsonSerializer.Serialize(design, StickerJsonContext.Default.StickerDesign));

        var path = Path.Combine(StickerDirectory, FileName);
        await File.WriteAllBytesAsync(path, RenderPng(design, streak));
        return path;
    }

    /// <summary>Opens the system share sheet with the sticker PNG.</summary>
    public async Task ShareAsync(StickerDesign design, int? streak)
    {
        var saved = await SaveAsync(design, streak);

        // Shared from the cache directory, which the FileProvider is allowed to expose.
        var shared = Path.Combine(FileSystem.CacheDirectory, FileName);
        File.Copy(saved, shared, overwrite: true);

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Share streak sticker",
            File = new ShareFile(shared, "image/png")
        });
    }

    private static byte[] RenderPng(StickerDesign design, int? streak)
    {
#if ANDROID
        using var context = new Microsoft.Maui.Graphics.Platform.PlatformBitmapExportContext(ExportSize, ExportSize);
        var drawable = new StickerDrawable { Design = design, Streak = streak };
        drawable.Draw(context.Canvas, new RectF(0, 0, ExportSize, ExportSize));

        using var stream = new MemoryStream();
        context.WriteToStream(stream);
        return stream.ToArray();
#else
        throw new PlatformNotSupportedException("Sticker export is only available on Android.");
#endif
    }

    private static bool IsValid(StickerDesign design)
        => Enum.IsDefined(design.Shape)
           && design.Text != null
           && Color.TryParse(design.ShapeColor, out _)
           && Color.TryParse(design.AccentColor, out _)
           && Color.TryParse(design.TextColor, out _);
}

[JsonSerializable(typeof(StickerDesign))]
internal sealed partial class StickerJsonContext : JsonSerializerContext
{
}
