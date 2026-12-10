namespace TiktokStreakSaver.Views;

/// <summary>Short skippable walkthrough shown over the lobby.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class TutorialView : Grid
{
    public const string SeenKey = "ui_tutorial_seen";

    private static readonly (string Icon, string Title, string Body)[] Steps =
    {
        ("bolt", "Welcome to Streak Saver", "A quick tour of the app. You can skip it at any time."),
        ("people", "Choose your friends", "Open Friends and add the people and groups that should get your message."),
        ("check", "Set a schedule", "In Settings, turn on the daily schedule and allow the permissions the app asks for."),
        ("spark", "Watch your flames", "Each friend has a flame that grows with the count. You can replay this tour from Settings.")
    };

    private readonly TaskCompletionSource _done = new();
    private readonly IconView _icon = new() { WidthRequest = 56, HeightRequest = 56, HorizontalOptions = LayoutOptions.Center };
    private readonly Label _title = new() { FontFamily = Services.ThemeService.BoldFont, FontSize = 22, HorizontalTextAlignment = TextAlignment.Center };
    private readonly Label _body = new() { FontSize = 15, HorizontalTextAlignment = TextAlignment.Center };
    private readonly Button _next = new() { Text = "Next", Style = (Style)Application.Current!.Resources["GradientButton"], HeightRequest = 52 };
    private int _step;

    public TutorialView()
    {
        BackgroundColor = Color.FromArgb("#E607070C");
        var skip = new Button { Text = "Skip", Style = (Style)Application.Current!.Resources["TextButton"], HeightRequest = 48 };
        skip.Clicked += (_, _) => _done.TrySetResult();
        _next.Clicked += async (_, _) =>
        {
            if (++_step >= Steps.Length) { _done.TrySetResult(); return; }
            Show();
            await Motion.EnterAsync((VisualElement)Children[0]);
        };
        var card = new Border
        {
            Style = (Style)Application.Current!.Resources["HeroCard"],
            Margin = new Thickness(24),
            VerticalOptions = LayoutOptions.Center,
            Content = new VerticalStackLayout { Spacing = 16, Children = { _icon, _title, _body, _next, skip } }
        };
        Add(new ScrollView { Content = card, VerticalOptions = LayoutOptions.Center });
        Show();
    }

    private void Show()
    {
        var (icon, title, body) = Steps[Math.Min(_step, Steps.Length - 1)];
        _icon.Icon = icon;
        _title.Text = title;
        _body.Text = body;
        if (_step == Steps.Length - 1) _next.Text = "Start";
    }

    public async Task PlayAsync()
    {
        await _done.Task;
        Preferences.Default.Set(SeenKey, true);
    }
}
