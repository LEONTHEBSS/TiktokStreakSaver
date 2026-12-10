using Microsoft.Maui.Layouts;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views.Personalize;

public enum PersonalizeToken { Style, Corners, Navigation, Background, Intensity, ProfileCard, Frame, Concept, Font }

/// <summary>
/// Wrapping single-choice chips for one personalization setting:
/// &lt;p:OptionChips Token="Style"/&gt;. Reads and writes ThemeService directly.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class OptionChips : ContentView
{
    public static readonly BindableProperty TokenProperty =
        BindableProperty.Create(nameof(Token), typeof(PersonalizeToken), typeof(OptionChips), PersonalizeToken.Style,
            propertyChanged: (bindable, _, _) => ((OptionChips)bindable).Build());

    private readonly FlexLayout _layout = new() { Wrap = FlexWrap.Wrap, JustifyContent = FlexJustify.Start };

    public OptionChips()
    {
        Content = _layout;
        Build();
        _ = new ViewLifetime(this, Build);
    }

    public PersonalizeToken Token
    {
        get => (PersonalizeToken)GetValue(TokenProperty);
        set => SetValue(TokenProperty, value);
    }

    /// <summary>Raised after a tap has changed the setting.</summary>
    public event EventHandler? SelectionChanged;

    private void Build()
    {
        var (names, selected, select) = Token switch
        {
            PersonalizeToken.Concept => Options(ThemeService.Concept, ThemeService.SetConcept),
            PersonalizeToken.Font => Options(ThemeService.Font, v => ThemeService.Font = v),
            PersonalizeToken.Corners => Options(ThemeService.Corners, v => ThemeService.Corners = v),
            PersonalizeToken.Navigation => Options(ThemeService.Navigation, v => ThemeService.Navigation = v),
            PersonalizeToken.Background => Options(ThemeService.Background, v => ThemeService.Background = v),
            PersonalizeToken.Intensity => Options(ThemeService.Intensity, v => ThemeService.Intensity = v),
            PersonalizeToken.ProfileCard => Options(ThemeService.ProfileCard, v => ThemeService.ProfileCard = v),
            PersonalizeToken.Frame => Options(ThemeService.Frame, v => ThemeService.Frame = v),
            _ => Options(ThemeService.Style, v => ThemeService.Style = v)
        };

        _layout.Children.Clear();
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            bool active = i == selected;
            var chip = new Border
            {
                Margin = new Thickness(4),
                Padding = new Thickness(16, 0),
                MinimumHeightRequest = 44,
                StrokeThickness = 1.5,
                Stroke = new SolidColorBrush(active ? ThemeService.Primary : Resource("Hairline")),
                BackgroundColor = active ? ThemeService.Primary.WithAlpha(0.16f) : Resource("SurfaceRaised"),
                Content = new Label
                {
                    Text = Spaced(names[i]),
                    FontFamily = Services.ThemeService.SemiFont,
                    FontSize = 13,
                    TextColor = Resource(active ? "TextPrimary" : "TextSecondary"),
                    VerticalOptions = LayoutOptions.Center
                }
            };
            Personalize.Corners.SetRadius(chip, (CornerRadius)Application.Current!.Resources["RadiusItem"]);
            SemanticProperties.SetDescription(chip, active ? $"{names[i]}, selected" : names[i]);

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                select(index);
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            };
            chip.GestureRecognizers.Add(tap);
            _layout.Children.Add(chip);
        }
    }

    private static (string[] Names, int Selected, Action<int> Select) Options<T>(T current, Action<T> set)
        where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        return (Enum.GetNames<T>(), Array.IndexOf(values, current), i => set(values[i]));
    }

    private static string Spaced(string name) => name switch { "NeonGrid" => "Neon grid", "Amoled" => "AMOLED", "Realistic3D" => "Realistic 3D", "NeonFuturist" => "Neon Futurist", "LiquidGlass" => "Liquid Glass",
        "LuxuryGame" => "Luxury Game", "LuxuryMinimal" => "Luxury Minimal", "SecularOne" => "Secular One", _ => name };

    // RadiusItem only exists once Apply has run; make sure it has before the first build.
    private static Color Resource(string key)
    {
        var resources = Application.Current!.Resources;
        if (!resources.ContainsKey("RadiusItem")) ThemeService.Apply();
        return resources.TryGetValue(key, out var value) && value is Color color ? color : Colors.Gray;
    }
}
