using TiktokStreakSaver.Services;
using TiktokStreakSaver.Views;

namespace TiktokStreakSaver.Pages;

/// <summary>
/// First-run welcome. Sign-in happens on TikTok's own page in <see cref="LoginPage"/>;
/// this screen collects nothing.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class WelcomePage : ContentPage
{
    public const string SeenKey = "ui_welcome_seen";

    private readonly EmberView _embers = new();
    private readonly FireView _fire = new() { WidthRequest = 160, HeightRequest = 190, HorizontalOptions = LayoutOptions.Center };
    private readonly VerticalStackLayout _stack = new() { Padding = new Thickness(28), Spacing = 16, VerticalOptions = LayoutOptions.Center };
    private bool _leaving;

    public WelcomePage()
    {
        BackgroundColor = Color.FromArgb("#07070C");

        _stack.Children.Add(_fire);
        _stack.Children.Add(new Label
        {
            Text = "Keep every streak alive",
            Style = Find("PageTitleLabel"),
            HorizontalTextAlignment = TextAlignment.Center
        });
        _stack.Children.Add(Feature("bolt", "Sends your streak message on your schedule"));
        _stack.Children.Add(Feature("people", "You choose which friends and groups get it"));
        _stack.Children.Add(Feature("check", "You sign in on TikTok's own page inside the app"));

        var signIn = new Button { Text = "Sign in with TikTok", Style = Find("GradientButton"), HeightRequest = 54 };
        signIn.Clicked += async (_, _) => await LeaveAsync(true);
        _stack.Children.Add(signIn);

        var later = new Button { Text = "Not now", Style = Find("TextButton"), HeightRequest = 44 };
        later.Clicked += async (_, _) => await LeaveAsync(false);
        _stack.Children.Add(later);

        if (!PlatformSupport.CanUseTikTok)
        {
            signIn.IsVisible = false;
            later.Text = "Continue";
            foreach (var feature in _stack.Children.OfType<Grid>()) feature.IsVisible = false;
            _stack.Children.Insert(_stack.Children.IndexOf(signIn), new Label
            {
                Text = PlatformSupport.TikTokNotReady,
                HorizontalTextAlignment = TextAlignment.Center
            });
        }

        var root = new Grid();
        root.Children.Add(_embers);
        root.Children.Add(new ScrollView { Content = _stack });
        Content = root;
    }

    private static Style Find(string key) => (Style)Application.Current!.Resources[key];

    private static View Feature(string icon, string text)
    {
        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star }
            },
            ColumnSpacing = 14
        };
        row.Add(new IconView { Icon = icon, Tint = ThemeService.Accent, VerticalOptions = LayoutOptions.Center }, 0);
        row.Add(new Label { Text = text, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap }, 1);
        return row;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _embers.Start();
        _fire.Start();
        await Motion.StaggerAsync(_stack);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _embers.Stop();
        _fire.Stop();
    }

    private async Task LeaveAsync(bool signIn)
    {
        if (_leaving) return;
        _leaving = true;
        Preferences.Default.Set(SeenKey, true);

        await Navigation.PopModalAsync();
        if (signIn)
            await Shell.Current.Navigation.PushAsync(new LoginPage());
    }
}
