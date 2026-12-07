using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Views.ThreeD;

namespace TiktokStreakSaver.Views;

/// <summary>
/// Cinematic intro (under 3 seconds, tap to skip): a spark ignites, the 3D flame logo turns
/// into place, the title closes up and a light sweeps across it.
/// Create it, add it over the page, await <see cref="PlayAsync"/>, then remove it.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class IntroView : Grid
{
    private readonly TaskCompletionSource _skip = new();
    private readonly EmberView _embers = new();
    private readonly FireView _fire = new() { WidthRequest = 190, HeightRequest = 230, Opacity = 0, Scale = 0.05 };
    private readonly FlameScene3D _logo = new()
    {
        WidthRequest = 270, HeightRequest = 270, Opacity = 0, Scale = 0.3,
        InputTransparent = true, SpinSpeed = 1.6
    };
    private readonly Ellipse _shock = new()
    {
        WidthRequest = 90, HeightRequest = 90, StrokeThickness = 3, Opacity = 0,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center
    };
    private readonly Label _title = new()
    {
        Text = "STREAK SAVER", FontFamily = "InterBold", FontSize = 28, Opacity = 0,
        TextColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center
    };
    private readonly BoxView _sweep = new()
    {
        WidthRequest = 70, HeightRequest = 80, Rotation = 18, TranslationX = -220,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
        Background = new LinearGradientBrush(new GradientStopCollection
        {
            new(Colors.Transparent, 0f), new(Color.FromRgba(255, 255, 255, 150), 0.5f), new(Colors.Transparent, 1f)
        }, new Point(0, 0), new Point(1, 0))
    };
    private readonly VerticalStackLayout _stage = new() { VerticalOptions = LayoutOptions.Center, Spacing = 6 };

    public IntroView()
    {
        BackgroundColor = Color.FromArgb("#05050A");
        _shock.Stroke = new SolidColorBrush(Services.ThemeService.Accent);

        var hero = new Grid { HeightRequest = 280 };
        _fire.HorizontalOptions = _logo.HorizontalOptions = LayoutOptions.Center;
        _fire.VerticalOptions = _logo.VerticalOptions = LayoutOptions.Center;
        hero.Children.Add(_fire);
        hero.Children.Add(_logo);
        hero.Children.Add(_shock);

        var titleBand = new Grid { HeightRequest = 48, WidthRequest = 300, IsClippedToBounds = true, HorizontalOptions = LayoutOptions.Center };
        titleBand.Children.Add(_title);
        titleBand.Children.Add(_sweep);

        _stage.Children.Add(hero);
        _stage.Children.Add(titleBand);

        Children.Add(_embers);
        Children.Add(_stage);
        Children.Add(new Label
        {
            Text = "Tap to skip", FontSize = 12, TextColor = Colors.White, Opacity = 0.4,
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.End, Margin = new Thickness(0, 0, 0, 36)
        });

        var catcher = new BoxView { Color = Colors.Transparent };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => _skip.TrySetResult();
        catcher.GestureRecognizers.Add(tap);
        Children.Add(catcher);
    }

    public async Task PlayAsync()
    {
        _embers.Start();
        _fire.Start();
        await Task.WhenAny(TimelineAsync(), _skip.Task);

        this.CancelAnimations();
        await Task.WhenAll(this.FadeTo(0, 260, Easing.CubicIn), _stage.ScaleTo(1.25, 260, Easing.CubicIn));
        _embers.Stop();
        _fire.Stop();
    }

    private async Task TimelineAsync()
    {
        // Ignition
        _ = _fire.FadeTo(1, 200);
        await _fire.ScaleTo(1, 550, Easing.CubicOut);
        if (_skip.Task.IsCompleted) return;

        // Shockwave, then the 3D logo turns out of the flame
        _shock.Opacity = 0.9;
        _ = _shock.ScaleTo(5, 600, Easing.CubicOut);
        _ = _shock.FadeTo(0, 600);
        _logo.RotationY = -80;
        _ = _fire.FadeTo(0.25, 500);
        _ = _logo.FadeTo(1, 350);
        _ = _logo.RotateYTo(0, 700, Easing.CubicOut);
        await _logo.ScaleTo(1, 700, Easing.SpringOut);
        if (_skip.Task.IsCompleted) return;

        // Title, then the light sweep
        _title.TranslationY = 18;
        _ = _title.FadeTo(1, 300);
        _ = _title.TranslateTo(0, 0, 350, Easing.CubicOut);
        new Animation(v => _title.CharacterSpacing = 12 - 9 * v).Commit(_title, "spacing", 16, 450, Easing.CubicOut);
        await Task.Delay(350);
        await _sweep.TranslateTo(220, 0, 600, Easing.CubicInOut);
        await Task.Delay(250);
    }
}
