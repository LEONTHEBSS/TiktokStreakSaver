namespace TiktokStreakSaver.Services;

public enum AppStyle { Midnight, Glass, Amoled }

public enum CornerStyle { Sharp, Rounded, Soft }

public enum NavType { Floating, Docked, Minimal }

public enum BackgroundEffect { None, Embers, Aurora, Starfield, NeonGrid, Wireframe }

public enum Concept { Realistic3D, NeonFuturist, LiquidGlass, LuxuryGame, LuxuryMinimal }

public enum FontChoice { Rubik, Heebo, Assistant, SecularOne, Karantina }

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
        ("Ember", "#FF5A1A", "#FE2C55"),
        ("Cyber", "#FE2C55", "#25F4EE"),
        ("Liquid", "#7B6CFF", "#25D8F4"),
        ("Gold", "#D99A16", "#8B3DFF"),
        ("Champagne", "#A8845A", "#E9DCC3"),
    };

    /// <summary>Raised after any personalization value changes and resources are applied.</summary>
    public static event EventHandler? Changed;

    public static int ThemeIndex => Math.Clamp(Preferences.Default.Get(ThemeKey, 5), 0, Themes.Length - 1);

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

    public static Concept Concept => Read("ui_concept", Concept.Realistic3D);

    public static FontChoice Font
    {
        get => Read("ui_font", FontChoice.Rubik);
        set => Write("ui_font", value);
    }

    public static string BodyFont => Faces.Body;
    public static string MediumFont => Faces.Body;
    public static string SemiFont => Faces.Semi;
    public static string BoldFont => Faces.Bold;

    private static (string Body, string Semi, string Bold) Faces => Font switch
    {
        FontChoice.Heebo => ("HeeboLight", "HeeboSemi", "HeeboSemi"),
        FontChoice.Assistant => ("AssistantRegular", "AssistantBold", "AssistantBold"),
        FontChoice.SecularOne => ("RubikRegular", "SecularOne", "SecularOne"),
        FontChoice.Karantina => ("RubikRegular", "RubikSemi", "Karantina"),
        _ => ("RubikRegular", "RubikSemi", "RubikBlack")
    };

    /// <summary>A preset of every design setting; each one can still be changed on its own afterwards.</summary>
    public static void SetConcept(Concept concept)
    {
        var (theme, style, corners, background, font, icon) = concept switch
        {
            Concept.NeonFuturist => (6, AppStyle.Midnight, CornerStyle.Sharp, BackgroundEffect.NeonGrid, FontChoice.Karantina, "solar"),
            Concept.LiquidGlass => (7, AppStyle.Glass, CornerStyle.Soft, BackgroundEffect.Aurora, FontChoice.Assistant, "azure"),
            Concept.LuxuryGame => (8, AppStyle.Midnight, CornerStyle.Rounded, BackgroundEffect.Starfield, FontChoice.SecularOne, "gold"),
            Concept.LuxuryMinimal => (9, AppStyle.Amoled, CornerStyle.Rounded, BackgroundEffect.None, FontChoice.Heebo, "minimal"),
            _ => (5, AppStyle.Midnight, CornerStyle.Rounded, BackgroundEffect.Embers, FontChoice.Rubik, "classic")
        };
        Preferences.Default.Set("ui_concept", (int)concept);
        Preferences.Default.Set(ThemeKey, theme);
        Preferences.Default.Set(StyleKey, (int)style);
        Preferences.Default.Set(CornersKey, (int)corners);
        Preferences.Default.Set(BackgroundKey, (int)background);
        Preferences.Default.Set("ui_font", (int)font);
        AppIconService.Select(icon);
        Notify();
    }

    private static void ApplyConcept(ResourceDictionary resources)
    {
        var (body, semi, bold) = Faces;
        resources["BodyFont"] = body;
        resources["MediumFont"] = body;
        resources["SemiFont"] = semi;
        resources["BoldFont"] = bold;
        resources["TitleFont"] = bold;
        resources["SectionFont"] = semi;
        resources["TitleSize"] = Font == FontChoice.Karantina ? 44.0 : 32.0;
        resources["SectionSize"] = 17.0;
        resources["SectionSpacing"] = 0.0;
        resources["SectionTransform"] = TextTransform.None;
        resources["TitleSpacing"] = 0.0;

        var primary = Primary;
        var accent = Accent;
        static Color Hex(string v) => Color.FromArgb(v);

        // Card body (top, bottom), outline (top, bottom), outline width, glow.
        var (top, bottom, edgeTop, edgeBottom, width, glow, glowOpacity) = Concept switch
        {
            Concept.NeonFuturist => (Hex("#F20A0A18"), Hex("#F2050509"), accent, primary, 1.8, accent, 0.55f),
            Concept.LiquidGlass => (Hex("#40FFFFFF"), Hex("#14FFFFFF"), Hex("#B3FFFFFF"), accent.WithAlpha(0.5f), 1.2, primary, 0.45f),
            Concept.LuxuryGame => (Hex("#F52E1C52"), Hex("#F5140C26"), Hex("#FFFFE7A3"), Hex("#FF8A5A10"), 2.4, Hex("#FFB000"), 0.45f),
            Concept.LuxuryMinimal => (Hex("#FF141316"), Hex("#FF0B0A0C"), Hex("#66E9DCC3"), Hex("#1AE9DCC3"), 0.8, Colors.Black, 0.6f),
            _ => (Hex("#F2241C2E"), Mix(Hex("#120C16"), primary, 0.2f).WithAlpha(0.95f), Hex("#80FFFFFF"), primary.WithAlpha(0.65f), 1.2, primary, 0.5f)
        };
        if (HighContrast)
            (top, bottom, edgeTop, edgeBottom, glowOpacity) = (Hex("#101016"), Hex("#101016"), Colors.White, Colors.White, 0f);

        resources["CardFillBrush"] = Linear(new Point(0.35, 1), (top, 0f), (bottom, 1f));
        resources["CardStrokeBrush"] = Linear(new Point(0.35, 1), (edgeTop, 0f), (edgeBottom.WithAlpha(edgeBottom.Alpha * 0.35f), 0.5f), (edgeBottom, 1f));
        resources["HeroStrokeBrush"] = Linear(new Point(1, 1), (accent, 0f), (edgeTop, 0.5f), (primary, 1f));
        resources["CardStrokeWidth"] = width;
        resources["CardShadow"] = new Shadow { Brush = new SolidColorBrush(glow), Radius = 22, Offset = new Point(0, 8), Opacity = glowOpacity };
        resources["ActionGradientBrush"] = Concept switch
        {
            Concept.Realistic3D => Linear(new Point(0, 1), (Hex("#FF9A3A"), 0f), (Hex("#FF5A1A"), 0.4f), (Hex("#C8102E"), 1f)),
            Concept.LuxuryGame => Linear(new Point(0, 1), (Hex("#FFD86B"), 0f), (Hex("#D18A0C"), 0.55f), (Hex("#8A4E00"), 1f)),
            Concept.LuxuryMinimal => Linear(new Point(0, 1), (Hex("#9A7A52"), 0f), (Hex("#6E5536"), 1f)),
            _ => Linear(new Point(1, 1), (primary, 0f), (Mix(primary, accent, 0.55f), 1f))
        };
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
        ApplyConcept(resources);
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
