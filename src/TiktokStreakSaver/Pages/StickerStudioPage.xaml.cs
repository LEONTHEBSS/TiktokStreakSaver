using TiktokStreakSaver.Services;
using TiktokStreakSaver.Views.Stickers;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class StickerStudioPage : ContentPage, IQueryAttributable
{
    private static readonly string[] Palette =
        ["#FF7A18", "#FFD54A", "#FF3D6E", "#8B5CF6", "#2F80ED", "#22C58B", "#FFFFFF", "#161823"];

    private readonly StickerService _stickers = new();
    private readonly StickerDrawable _drawable = new();
    private readonly StickerDesign _design;
    private IDispatcherTimer? _timer;

    public StickerStudioPage() : this(null)
    {
    }

    public StickerStudioPage(int? currentStreak)
    {
        InitializeComponent();

        _design = _stickers.LoadDesign();
        _drawable.Design = _design;
        Preview.Drawable = _drawable;

        TextEntry.MaxLength = StickerDesign.MaxTextLength;
        TextEntry.Text = _design.Text;

        BuildShapeOptions();
        BuildSwatches(ShapeColors, "Main color", () => _design.ShapeColor, c => _design.ShapeColor = c);
        BuildSwatches(AccentColors, "Accent color", () => _design.AccentColor, c => _design.AccentColor = c);
        BuildSwatches(TextColors, "Text color", () => _design.TextColor, c => _design.TextColor = c);

        SetStreak(currentStreak);
    }

    /// <summary>Shell navigation: StickerStudioPage?streak=12</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("streak", out var value) && int.TryParse(value?.ToString(), out var streak))
            SetStreak(streak);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (_timer == null)
        {
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(33);
            _timer.Tick += OnTick;
        }
        _timer.Start();
    }

    protected override void OnDisappearing()
    {
        _timer?.Stop();
        base.OnDisappearing();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _drawable.Phase = (_drawable.Phase + 0.09f) % MathF.Tau;
        Preview.Invalidate();
    }

    private void SetStreak(int? streak)
    {
        _drawable.Streak = streak is > 0 ? streak : null;

        StreakRow.IsVisible = _drawable.Streak != null;
        StreakLabel.Text = $"Show my streak ({_drawable.Streak})";
        StreakSwitch.IsToggled = _design.ShowStreak;
        Preview.Invalidate();
    }

    private void BuildShapeOptions()
    {
        var buttons = new List<(StickerShape Shape, Button Button)>();

        void Highlight()
        {
            foreach (var (shape, button) in buttons)
                button.Opacity = shape == _design.Shape ? 1 : 0.45;
        }

        foreach (var shape in Enum.GetValues<StickerShape>())
        {
            var button = new Button { Text = shape.ToString(), Margin = new Thickness(0, 0, 8, 8) };
            button.Clicked += (_, _) =>
            {
                _design.Shape = shape;
                Highlight();
                Preview.Invalidate();
            };
            buttons.Add((shape, button));
            ShapeOptions.Children.Add(button);
        }

        Highlight();
    }

    private void BuildSwatches(Layout host, string name, Func<string> get, Action<string> set)
    {
        var swatches = new List<(string Hex, Button Button)>();

        void Highlight()
        {
            foreach (var (hex, button) in swatches)
                button.BorderWidth = string.Equals(hex, get(), StringComparison.OrdinalIgnoreCase) ? 4 : 1;
        }

        foreach (var hex in Palette)
        {
            var button = new Button
            {
                BackgroundColor = Color.FromArgb(hex),
                BorderColor = Colors.Gray,
                WidthRequest = 44,
                HeightRequest = 44,
                CornerRadius = 22,
                Padding = 0,
                Margin = new Thickness(0, 0, 8, 8)
            };
            SemanticProperties.SetDescription(button, $"{name} {hex}");
            button.Clicked += (_, _) =>
            {
                set(hex);
                Highlight();
                Preview.Invalidate();
            };
            swatches.Add((hex, button));
            host.Children.Add(button);
        }

        Highlight();
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        // Raised during construction, before the design is loaded.
        if (_design == null) return;

        _design.Text = e.NewTextValue ?? string.Empty;
        Preview.Invalidate();
    }

    private void OnStreakToggled(object? sender, ToggledEventArgs e)
    {
        _design.ShowStreak = e.Value;
        Preview.Invalidate();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
        => await RunAsync("Save sticker", async () =>
        {
            await _stickers.SaveAsync(_design, _drawable.Streak);
            await DisplayAlert("Sticker saved", "Saved inside the app. Use Share to send it yourself.", "OK");
        });

    private async void OnShareClicked(object? sender, EventArgs e)
        => await RunAsync("Share sticker", () => _stickers.ShareAsync(_design, _drawable.Streak));

    private async Task RunAsync(string title, Func<Task> action)
    {
        SaveButton.IsEnabled = ShareButton.IsEnabled = false;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            await DisplayAlert(title, $"Something went wrong: {ex.Message}", "OK");
        }
        finally
        {
            SaveButton.IsEnabled = ShareButton.IsEnabled = true;
        }
    }
}
