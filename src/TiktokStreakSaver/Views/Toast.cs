using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views;

/// <summary>Short animated message shown at the top of a page.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class Toast
{
    private const string Marker = "toast";

    public static async void Show(ContentPage page, string text, string icon = "check")
    {
        try
        {
            if (page.Content is not Grid root) return;

            foreach (var old in root.Children.OfType<Border>().Where(b => b.ClassId == Marker).ToList())
                root.Children.Remove(old);

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                ColumnSpacing = 10
            };
            row.Add(new IconView { Icon = icon, Tint = ThemeService.Accent, VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(new Label { Text = text, FontFamily = Services.ThemeService.MediumFont, VerticalOptions = LayoutOptions.Center }, 1);

            var toast = new Border
            {
                ClassId = Marker,
                InputTransparent = true,
                VerticalOptions = LayoutOptions.Start,
                Margin = new Thickness(16, 12),
                Padding = new Thickness(16, 12),
                BackgroundColor = Color.FromArgb("#F2222230"),
                Stroke = new SolidColorBrush(ThemeService.Primary),
                StrokeShape = new RoundRectangle { CornerRadius = 18 },
                Content = row
            };
            Grid.SetRowSpan(toast, Math.Max(1, root.RowDefinitions.Count));
            Grid.SetColumnSpan(toast, Math.Max(1, root.ColumnDefinitions.Count));
            root.Children.Add(toast);

            bool animate = ThemeService.EffectsEnabled;
            if (animate)
            {
                toast.Opacity = 0;
                toast.TranslationY = -40;
                await Task.WhenAll(toast.FadeTo(1, 220), toast.TranslateTo(0, 0, 320, Easing.SpringOut));
            }
            await Task.Delay(2600);
            if (animate)
                await Task.WhenAll(toast.FadeTo(0, 200), toast.TranslateTo(0, -40, 200, Easing.CubicIn));
            root.Children.Remove(toast);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Toast failed: {ex.Message}");
        }
    }
}
