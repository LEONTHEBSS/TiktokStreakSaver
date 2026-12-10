using System.Diagnostics;
using Microsoft.Maui.Graphics.Platform;
using TiktokStreakSaver.Services;
using IImage = Microsoft.Maui.Graphics.IImage;

namespace TiktokStreakSaver.Views;

/// <summary>
/// The master streak flame, played from a 60 frame sprite sheet (2 s loop) on the frame clock.
/// Only the sheets on screen are decoded: they are shared between views and freed with the last one.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class FireView : GraphicsView, IDrawable
{
    private const int Cols = 10, Rows = 6, Frames = 60;
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static readonly Dictionary<string, (Task<IImage?> Image, int Users)> Sheets = new();

    // Milestones: yellow, orange (7+), red-pink (60+), blue (200+), purple (300+), emerald, gold, rainbow.
    private static readonly (int Floor, string Tier)[] Tiers =
    {
        (1000, "rainbow"), (700, "gold"), (500, "emerald"), (300, "purple"),
        (200, "blue"), (60, "redpink"), (7, "orange"), (0, "yellow")
    };

    private IImage? _sheet;
    private string? _held;
    private string _tier = "orange";
    private bool _small, _lit = true, _running;

    public FireView()
    {
        Drawable = this;
        InputTransparent = true;
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => { Stop(); Release(); };
    }

    public static string TierFor(int days) => Tiers.First(t => days >= t.Floor).Tier;

    public string Tier
    {
        get => _tier;
        set { if (_tier == value) return; _tier = value; Reload(); }
    }

    /// <summary>Use the simplified badge sheet (up to 48 dp).</summary>
    public bool Small
    {
        get => _small;
        set { if (_small == value) return; _small = value; Reload(); }
    }

    /// <summary>An unlit flame is the grey "pending" one.</summary>
    public bool Lit
    {
        get => _lit;
        set { if (_lit == value) return; _lit = value; Reload(); }
    }

    public void Start()
    {
        _running = true;
        Reload();
        if (!ThemeService.EffectsEnabled) { this.AbortAnimation("flame"); return; }
        if (!this.AnimationIsRunning("flame"))
            new Animation(_ => Invalidate()).Commit(this, "flame", 16, 2000, repeat: () => _running);
    }

    public void Stop()
    {
        _running = false;
        this.AbortAnimation("flame");
    }

    private string Wanted => $"flame_{(_lit ? _tier : "grey")}{(_small ? "_badge" : "")}.webp";

    private async void Reload()
    {
        if (!_running) return;
        var name = Wanted;
        if (name == _held) { Invalidate(); return; }
        Release();
        _held = name;
        var entry = Sheets.TryGetValue(name, out var cached) ? cached : (Image: Load(name), Users: 0);
        Sheets[name] = (entry.Image, entry.Users + 1);
        var image = await entry.Image;
        if (_held != name) return;
        _sheet = image;
        Invalidate();
    }

    private void Release()
    {
        _sheet = null;
        if (_held == null || !Sheets.TryGetValue(_held, out var entry)) { _held = null; return; }
        if (entry.Users > 1) Sheets[_held] = (entry.Image, entry.Users - 1);
        else
        {
            Sheets.Remove(_held);
            entry.Image.ContinueWith(t => t.Result?.Dispose(), TaskScheduler.FromCurrentSynchronizationContext());
        }
        _held = null;
    }

    private static async Task<IImage?> Load(string name)
    {
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync(name);
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            memory.Position = 0;
            return PlatformImage.FromStream(memory);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"FireView: {name}: {ex.Message}");
            return null;
        }
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (_sheet == null) return;
        var size = Math.Min(rect.Width, rect.Height);
        var x = rect.Center.X - size / 2;
        var y = rect.Center.Y - size / 2;
        var frame = ThemeService.EffectsEnabled ? Clock.Elapsed.TotalSeconds / 2.0 % 1.0 * Frames : 18;
        var first = (int)frame % Frames;
        var blend = (float)(frame - Math.Floor(frame));
        Cell(canvas, first, x, y, size, 1f);
        if (blend > 0.02f) Cell(canvas, (first + 1) % Frames, x, y, size, blend);
    }

    private void Cell(ICanvas canvas, int i, float x, float y, float size, float alpha)
    {
        canvas.SaveState();
        canvas.Alpha = alpha;
        canvas.ClipRectangle(x, y, size, size);
        canvas.DrawImage(_sheet, x - i % Cols * size, y - i / Cols * size, size * Cols, size * Rows);
        canvas.RestoreState();
    }
}
