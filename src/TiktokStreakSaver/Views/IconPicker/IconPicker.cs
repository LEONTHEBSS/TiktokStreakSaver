using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views;

/// <summary>Row of launcher icons; tapping one selects it. Hidden where icons cannot be changed.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class IconPicker : ContentView
{
    private readonly List<(string Key, Border Frame, Label Name)> _tiles = new();

    /// <summary>Raised after the user picks a different icon; the argument is its key.</summary>
    public event EventHandler<string>? IconSelected;

    public IconPicker()
    {
        IsVisible = AppIconService.IsSupported;
        if (!IsVisible) return;

        var row = new Grid { ColumnSpacing = 8 };
        foreach (var option in AppIconService.Options)
        {
            var frame = new Border
            {
                WidthRequest = 64,
                HeightRequest = 64,
                Padding = 4,
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = 20 },
                HorizontalOptions = LayoutOptions.Center,
                Content = new Image { Source = Preview(option.Resource), Aspect = Aspect.AspectFit }
            };
            var name = new Label { Text = option.Name, FontSize = 12, HorizontalOptions = LayoutOptions.Center };
            var tile = new VerticalStackLayout { Spacing = 6, Children = { frame, name } };
            SemanticProperties.SetDescription(tile, $"{option.Name} app icon");

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Pick(option.Key);
            tile.GestureRecognizers.Add(tap);

            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            row.Add(tile, _tiles.Count);
            _tiles.Add((option.Key, frame, name));
        }

        Content = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                row,
                new Label
                {
                    Text = "The icon changes after you leave the app. Some launchers then remove the home screen shortcut; add it again from the app list.",
                    FontSize = 12,
                    Opacity = 0.65
                }
            }
        };

        Loaded += (_, _) =>
        {
            ThemeService.Changed -= OnThemeChanged;
            ThemeService.Changed += OnThemeChanged;
            Refresh();
        };
        Unloaded += (_, _) => ThemeService.Changed -= OnThemeChanged;
        Refresh();
    }

    private void OnThemeChanged(object? sender, EventArgs e) => Refresh();

    private void Pick(string key)
    {
        if (key == AppIconService.SelectedKey) return;
        AppIconService.Select(key);
        Refresh();
        IconSelected?.Invoke(this, key);
    }

    public void Refresh()
    {
        var selected = AppIconService.SelectedKey;
        foreach (var (key, frame, name) in _tiles)
        {
            var on = key == selected;
            frame.Stroke = new SolidColorBrush(on ? ThemeService.Accent : Colors.Transparent);
            name.Opacity = on ? 1 : 0.65;
        }
    }

    /// <summary>Renders the real launcher resource, so the preview cannot drift from the icon.</summary>
    private static ImageSource? Preview(string resource)
    {
#if ANDROID
        try
        {
            var context = global::Android.App.Application.Context;
            var id = context.Resources!.GetIdentifier(resource, "mipmap", context.PackageName);
            var drawable = context.GetDrawable(id)!;
            using var bitmap = global::Android.Graphics.Bitmap.CreateBitmap(192, 192, global::Android.Graphics.Bitmap.Config.Argb8888!)!;
            using var canvas = new global::Android.Graphics.Canvas(bitmap);
            drawable.SetBounds(0, 0, 192, 192);
            drawable.Draw(canvas);
            using var stream = new MemoryStream();
            bitmap.Compress(global::Android.Graphics.Bitmap.CompressFormat.Png!, 100, stream);
            var bytes = stream.ToArray();
            return ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"IconPicker: preview failed: {ex.Message}");
        }
#endif
        return null;
    }
}
