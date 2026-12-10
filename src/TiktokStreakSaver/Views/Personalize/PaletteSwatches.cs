using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views.Personalize;

/// <summary>Wrapping row of colour palette swatches bound to ThemeService.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class PaletteSwatches : ContentView
{
    private readonly FlexLayout _layout = new() { Wrap = FlexWrap.Wrap, JustifyContent = FlexJustify.Center };

    public PaletteSwatches()
    {
        Content = _layout;
        Build();
        _ = new ViewLifetime(this, Build);
    }

    /// <summary>Raised after a tap has changed the palette.</summary>
    public event EventHandler? SelectionChanged;

    private void Build()
    {
        _layout.Children.Clear();
        for (int i = 0; i < ThemeService.Themes.Length; i++)
        {
            int index = i;
            var theme = ThemeService.Themes[i];
            bool selected = i == ThemeService.ThemeIndex;
            var swatch = new Border
            {
                WidthRequest = 44,
                HeightRequest = 44,
                Margin = new Thickness(6),
                StrokeThickness = 3,
                Stroke = new SolidColorBrush(selected ? Colors.White : Colors.Transparent),
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                Scale = selected ? 1.12 : 1,
                Background = new LinearGradientBrush(
                    new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb(theme.A), 0f),
                        new GradientStop(Color.FromArgb(theme.B), 1f)
                    },
                    new Point(0, 0),
                    new Point(1, 1))
            };
            SemanticProperties.SetDescription(swatch, $"{theme.Name} theme{(selected ? ", selected" : "")}");

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                ThemeService.SetTheme(index);
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            };
            swatch.GestureRecognizers.Add(tap);
            _layout.Children.Add(swatch);
        }
    }
}
