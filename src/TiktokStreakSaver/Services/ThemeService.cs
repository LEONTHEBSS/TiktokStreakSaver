namespace TiktokStreakSaver.Services;

public enum AppStyle { Midnight, Glass, Amoled }

public enum CornerStyle { Sharp, Rounded, Soft }

public enum NavType { Floating, Docked, Minimal }

public enum BackgroundEffect { None, Embers, Aurora, Starfield, NeonGrid, Wireframe }

public enum AnimationIntensity { Off, Subtle, Full }

public enum CardDesign { Classic, Banner, Compact }

public enum AvatarFrame { None, Ring, Spin, Pulse, Orbit }

/// <summary>
/// Personalization: visual style, colour palette, shape, background, motion and profile card.
/// Applying overrides the design tokens at application level, so DynamicResource consumers
/// update live.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class ThemeService
{
    private const string ThemeKey = "ui_theme";
    private const string EffectsKey = "ui_effects";
    private const string StyleKey = "ui_style";
    private const string CornersKey = "ui_corners";
    private const string NavKey = "ui_nav";
    private const string BackgroundKey = "ui_background";
    private const string MotionKey = "ui_motion";
    private const string CardKey = "ui_card";
    private const string FrameKey = "ui_frame";

    public static readonly (string Name, string A, string B)[] Themes =
    {
        ("TikTok", "#FE2C55", "#25F4EE"),
        ("Violet", "#8B5CF6", "#22D3EE"),
        ("Sunset", "#FF7A18", "#FFD60A"),
        ("Mint", "#00B874", "#00B3FF"),
        ("Neon", "#FF2D95", "#7C3AED"),
    };

    /// <summary>Raised after any personalization value changes and resources are applied.</summary>
    public static event EventHandler? Changed;

    public static int ThemeIndex => Math.Clamp(Preferences.Default.Get(ThemeKey, 0), 0, Themes.Length - 1);

    public static Color Primary => Color.FromArgb(Themes[ThemeIndex].A);

    public static Color Accent => Color.FromArgb(Themes[ThemeIndex].B);

    /// <summary>Android "remove animations" (animator duration scale 0).</summary>
    public static bool SystemReducesMotion
    {
        get
        {
#if ANDROID
            return Android.Provider.Settings.Global.GetFloat(Android.App.Application.Context.ContentResolver,
                Android.Provider.Settings.Global.AnimatorDurationScale, 1f) == 0f;
#else
            return false;
#endif
        }
    }

    public static bool EffectsEnabled
    {
        get => Preferences.Default.Get(EffectsKey, true) && !SystemReducesMotion;
        set
        {
            if (value == Preferences.Default.Get(EffectsKey, true)) return;
            Preferences.Default.Set(EffectsKey, value);
            Notify();
        }
    }

    public static bool HighContrast
    {
        get => Preferences.Default.Get("ui_high_contrast", false);
        set
        {
            if (value == HighContrast) return;
            Preferences.Default.Set("ui_high_contrast", value);
            Apply();
            Notify();
        }
    }

    public static AppStyle Style
    {
        get => Read(StyleKey, AppStyle.Midnight);
        set => Write(StyleKey, value);
    }

    public static CornerStyle Corners
    {
        get => Read(CornersKey, CornerStyle.Rounded);
        set => Write(CornersKey, value);
    }

    public static NavType Navigation
    {
        get => Read(NavKey, NavType.Floating);
        set => Write(NavKey, value);
    }

    public static BackgroundEffect Background
    {
        get => Read(BackgroundKey, BackgroundEffect.Embers);
        set => Write(BackgroundKey, value);
    }

    /// <summary>Off is the same switch as <see cref="EffectsEnabled"/> = false.</summary>
    public static AnimationIntensity Intensity
    {
        get
        {
            if (!EffectsEnabled) return AnimationIntensity.Off;
            var stored = Read(MotionKey, AnimationIntensity.Full);
            return stored == AnimationIntensity.Off ? AnimationIntensity.Full : stored;
        }
        set
        {
            if (value == Intensity) return;
            Preferences.Default.Set(EffectsKey, value != AnimationIntensity.Off);
            if (value != AnimationIntensity.Off)
                Preferences.Default.Set(MotionKey, (int)value);
            Notify();
        }
    }

    /// <summary>Speed and amplitude multiplier for decorative animation: 0, 0.5 or 1.</summary>
    public static float MotionScale => Intensity switch
    {
        AnimationIntensity.Off => 0f,
        AnimationIntensity.Subtle => 0.5f,
        _ => 1f
    };

    public static CardDesign ProfileCard
    {
        get => Read(CardKey, CardDesign.Classic);
        set => Write(CardKey, value);
    }

    public static AvatarFrame Frame
    {
        get => Read(FrameKey, AvatarFrame.Ring);
        set => Write(FrameKey, value);
    }

    public static void SetTheme(int index)
    {
        Preferences.Default.Set(ThemeKey, Math.Clamp(index, 0, Themes.Length - 1));
        Notify();
    }

    public static void Apply()
    {
        var resources = Application.Current?.Resources;
        if (resources == null) return;

        ApplyStyle(resources);
        ApplyPalette(resources);
        ApplyShape(resources);
    }

    public static Color Mix(Color from, Color to, float amount) => new(
        from.Red + (to.Red - from.Red) * amount,
        from.Green + (to.Green - from.Green) * amount,
        from.Blue + (to.Blue - from.Blue) * amount);

    // Midnight must match the defaults in Colors.xaml. All three are dark, so text tokens are shared.
    private static void ApplyStyle(ResourceDictionary resources)
    {
        var (background, surface, raised, input, glass, hairline, glow) = Style switch
        {
            AppStyle.Glass => ("#0B0B18", "#B31B1B2C", "#CC2A2A40", "#99101020", "#D91C1C2E", "#33FFFFFF", 1.0),
            AppStyle.Amoled => ("#000000", "#0A0A0D", "#17171C", "#050507", "#F5080809", "#26FFFFFF", 0.0),
            _ => ("#07070C", "#12121B", "#22222D", "#0F0F16", "#F2181821", "#1AFFFFFF", 1.0)
        };

        if (HighContrast)
        {
            (surface, raised, input, glass, hairline, glow) = ("#101016", "#1C1C26", "#000000", "#FF101016", "#B3FFFFFF", 0.0);
        }
        resources["TextSecondary"] = Color.FromArgb(HighContrast ? "#FFFFFF" : "#A6A7B5");
        resources["TextMuted"] = Color.FromArgb(HighContrast ? "#D6D6E0" : "#8A8BA0");

        resources["AppBackground"] = Color.FromArgb(background);
        resources["Surface"] = Color.FromArgb(surface);
        resources["SurfaceRaised"] = Color.FromArgb(raised);
        resources["SurfaceInput"] = Color.FromArgb(input);
        resources["SurfaceGlass"] = Color.FromArgb(glass);
        resources["Hairline"] = Color.FromArgb(hairline);
        resources["PageGlowOpacity"] = glow;

        // Typography and structure, so the three styles differ in more than colour.
        // Midnight: soft and layered. Glass: light, airy type over translucent panels.
        // AMOLED: editorial, with tracked uppercase section labels and crisp edges.
        var style = Style;
        resources["TitleFont"] = style == AppStyle.Glass ? "InterSemiBold" : "InterBold";
        resources["TitleSize"] = style switch { AppStyle.Glass => 30.0, AppStyle.Amoled => 34.0, _ => 32.0 };
        resources["TitleSpacing"] = style switch { AppStyle.Glass => 0.4, AppStyle.Amoled => -0.6, _ => 0.0 };
        resources["SectionFont"] = style == AppStyle.Amoled ? "InterBold" : "InterSemiBold";
        resources["SectionSize"] = style == AppStyle.Amoled ? 12.0 : 16.0;
        resources["SectionSpacing"] = style == AppStyle.Amoled ? 1.6 : 0.0;
        resources["SectionTransform"] = style == AppStyle.Amoled ? TextTransform.Uppercase : TextTransform.None;
        resources["CardStrokeWidth"] = style switch { AppStyle.Glass => 1.2, AppStyle.Amoled => 1.0, _ => 1.0 };
        resources["CardPadding"] = style switch
        {
            AppStyle.Glass => new Thickness(20),
            AppStyle.Amoled => new Thickness(16, 18),
            _ => new Thickness(18)
        };
        resources["PageGlowHeight"] = style == AppStyle.Glass ? 520.0 : 320.0;
        resources["TitleAccentWidth"] = style switch { AppStyle.Glass => 56.0, AppStyle.Amoled => 24.0, _ => 40.0 };
        resources["TitleAccentHeight"] = style == AppStyle.Amoled ? 2.0 : 4.0;
    }

    private static void ApplyPalette(ResourceDictionary resources)
    {
        var primary = Primary;
        var accent = Accent;
        var glow = Mix(primary, Colors.White, 0.22f);
        var hairline = (Color)resources["Hairline"];

        resources["Primary"] = primary;
        resources["PrimaryDark"] = primary;
        resources["Tertiary"] = primary;
        resources["Magenta"] = primary;
        resources["Secondary"] = accent;
        resources["Accent"] = accent;
        resources["PrimaryGlow"] = glow;
        resources["PrimaryTint"] = primary.WithAlpha(0.16f);
        resources["BrandGradientBrush"] = Linear(new Point(1, 0), (primary, 0f), (accent, 1f));
        resources["ActionGradientBrush"] = Linear(new Point(1, 1), (glow, 0f), (primary, 1f));
        resources["HeroStrokeBrush"] = Linear(new Point(1, 1), (primary, 0f), (hairline, 0.5f), (accent, 1f));
        var style = Style;
        resources["PageGlowBrush"] = style == AppStyle.Glass
            ? new RadialGradientBrush
            {
                // Two-colour wash behind the frosted panels.
                Center = new Point(0.3, 0.05),
                Radius = 1.1,
                GradientStops =
                {
                    new GradientStop(primary.WithAlpha(0.38f), 0f),
                    new GradientStop(accent.WithAlpha(0.16f), 0.5f),
                    new GradientStop(accent.WithAlpha(0f), 1f)
                }
            }
            : new RadialGradientBrush
            {
                Center = new Point(0.85, 0),
                Radius = 0.9,
                GradientStops =
                {
                    new GradientStop(primary.WithAlpha(0.28f), 0f),
                    new GradientStop(primary.WithAlpha(0f), 1f)
                }
            };
        resources["CardStrokeBrush"] = style switch
        {
            AppStyle.Glass => Linear(new Point(1, 1),
                (Colors.White.WithAlpha(0.32f), 0f), (Colors.White.WithAlpha(0.05f), 0.55f), (accent.WithAlpha(0.28f), 1f)),
            AppStyle.Amoled => new SolidColorBrush(primary.WithAlpha(0.3f)),
            _ => Linear(new Point(1, 1),
                (Colors.White.WithAlpha(0.22f), 0f), (hairline, 0.35f), (hairline, 0.75f), (accent.WithAlpha(0.22f), 1f))
        };
        if (HighContrast) resources["CardStrokeBrush"] = new SolidColorBrush(hairline);

        // Glass sheen: a touch of light at the top of every card.
        var surface = (Color)resources["Surface"];
        var lit = Mix(surface, Colors.White, HighContrast ? 0f : 0.05f).WithAlpha(surface.Alpha);
        resources["CardFillBrush"] = Linear(new Point(0.6, 1), (lit, 0f), (surface, 0.55f));
    }

    private static void ApplyShape(ResourceDictionary resources)
    {
        var (card, stat, item, small, dock, button, buttonLarge) = Corners switch
        {
            CornerStyle.Sharp => (8, 6, 6, 4, 8, 6, 8),
            CornerStyle.Soft => (32, 28, 24, 20, 34, 22, 26),
            _ => (24, 20, 16, 14, 26, 14, 18)
        };

        resources["RadiusCard"] = new CornerRadius(card);
        resources["RadiusStat"] = new CornerRadius(stat);
        resources["RadiusItem"] = new CornerRadius(item);
        resources["RadiusSmall"] = new CornerRadius(small);
        resources["RadiusDock"] = new CornerRadius(dock);
        resources["RadiusSheet"] = new CornerRadius(card, card, 0, 0);
        resources["ButtonRadius"] = button;
        resources["ButtonRadiusLarge"] = buttonLarge;

        var nav = Navigation;
        var docked = nav == NavType.Docked;
        resources["NavRadius"] = docked ? new CornerRadius(card, card, 0, 0) : new CornerRadius(Math.Min(30, dock + 4));
        resources["NavMargin"] = docked ? new Thickness(0) : new Thickness(12, 0, 12, 16);
        resources["NavAlignment"] = docked ? LayoutOptions.Fill : LayoutOptions.Center;
        resources["NavLabelsVisible"] = nav != NavType.Minimal;
    }

    private static T Read<T>(string key, T fallback) where T : struct, Enum
    {
        var value = (T)Enum.ToObject(typeof(T), Preferences.Default.Get(key, Convert.ToInt32(fallback)));
        return Enum.IsDefined(value) ? value : fallback;
    }

    private static void Write<T>(string key, T value) where T : struct, Enum
    {
        Preferences.Default.Set(key, Convert.ToInt32(value));
        Notify();
    }

    private static void Notify()
    {
        Apply();
        Changed?.Invoke(null, EventArgs.Empty);
    }

    private static LinearGradientBrush Linear(Point end, params (Color Color, float Offset)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = end };
        foreach (var stop in stops)
            brush.GradientStops.Add(new GradientStop(stop.Color, stop.Offset));
        return brush;
    }
}
