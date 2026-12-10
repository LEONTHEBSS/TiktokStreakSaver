namespace TiktokStreakSaver.Views;

/// <summary>
/// Custom floating pill navigation bar.
/// Handles tab switching via Shell routing and manages visual active-state indicators.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class FloatingNavBar : ContentView
{
    /// <summary>
    /// Bindable property to set which tab is currently selected.
    /// Values: "Dashboard", "History", "Friends", "Achievements", "Profile"
    /// </summary>
    public static readonly BindableProperty CurrentTabProperty =
        BindableProperty.Create(nameof(CurrentTab), typeof(string), typeof(FloatingNavBar), "Dashboard",
            propertyChanged: OnCurrentTabChanged);

    public string CurrentTab
    {
        get => (string)GetValue(CurrentTabProperty);
        set => SetValue(CurrentTabProperty, value);
    }

    public FloatingNavBar()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += (_, _) => Services.ThemeService.Changed -= OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateVisualState(CurrentTab);

    private void OnLoaded(object? sender, EventArgs e)
    {
        Services.ThemeService.Changed -= OnThemeChanged;
        Services.ThemeService.Changed += OnThemeChanged;
        UpdateVisualState(CurrentTab);

        var indicator = CurrentTab switch
        {
            "Achievements" => AchievementsIndicator,
            "History" => HistoryIndicator,
            "Friends" => FriendsIndicator,
            "Profile" => ProfileIndicator,
            _ => DashboardIndicator
        };
        if (!Services.ThemeService.EffectsEnabled) return;
        _ = Motion.PopAsync(indicator);
        indicator.TranslationY = 8;
        _ = indicator.TranslateTo(0, 0, 320, Easing.SpringOut);
    }

    protected override void OnParentSet()
    {
        base.OnParentSet();
        UpdateVisualState(CurrentTab);
    }

    private static void OnCurrentTabChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is FloatingNavBar nav && newValue is string tab)
            nav.UpdateVisualState(tab);
    }

    private Color GetThemeColor(string key, string fallbackHex)
    {
        if (Application.Current != null && Application.Current.Resources.TryGetValue(key, out var resource) && resource is Color color)
            return color;
        return Color.FromArgb(fallbackHex);
    }

    private void UpdateVisualState(string activeTab)
    {
        var activeBg = GetThemeColor("PrimaryTint", "#29FE2C55");
        var activeText = GetThemeColor("Primary", "#FE2C55");
        var inactiveText = GetThemeColor("TextMuted", "#73748A");

        DashboardIndicator.BackgroundColor = Colors.Transparent;
        DashboardIndicator.Background = null;
        HistoryIndicator.BackgroundColor = Colors.Transparent;
        HistoryIndicator.Background = null;
        FriendsIndicator.BackgroundColor = Colors.Transparent;
        FriendsIndicator.Background = null;
        ProfileIndicator.BackgroundColor = Colors.Transparent;
        ProfileIndicator.Background = null;
        AchievementsIndicator.BackgroundColor = Colors.Transparent;
        AchievementsIndicator.Background = null;

        DashboardIcon.Fill = new SolidColorBrush(inactiveText);
        HistoryIcon.Fill = new SolidColorBrush(inactiveText);
        FriendsIcon.Fill = new SolidColorBrush(inactiveText);
        ProfileIcon.Fill = new SolidColorBrush(inactiveText);
        AchievementsIcon.Fill = new SolidColorBrush(inactiveText);

        DashboardLabel.TextColor = inactiveText;
        HistoryLabel.TextColor = inactiveText;
        FriendsLabel.TextColor = inactiveText;
        ProfileLabel.TextColor = inactiveText;
        AchievementsLabel.TextColor = inactiveText;

        Border activeIndicator;
        Microsoft.Maui.Controls.Shapes.Path activeIcon;
        Label activeLabel;
        switch (activeTab)
        {
            case "History":
                activeIndicator = HistoryIndicator; activeIcon = HistoryIcon; activeLabel = HistoryLabel; break;
            case "Friends":
                activeIndicator = FriendsIndicator; activeIcon = FriendsIcon; activeLabel = FriendsLabel; break;
            case "Achievements":
                activeIndicator = AchievementsIndicator; activeIcon = AchievementsIcon; activeLabel = AchievementsLabel; break;
            case "Profile":
                activeIndicator = ProfileIndicator; activeIcon = ProfileIcon; activeLabel = ProfileLabel; break;
            default:
                activeIndicator = DashboardIndicator; activeIcon = DashboardIcon; activeLabel = DashboardLabel; break;
        }
        activeIndicator.Background = Application.Current?.Resources["ActionGradientBrush"] as Brush;
        activeIcon.Fill = new SolidColorBrush(Colors.White);
        activeLabel.TextColor = activeText;
    }

    private async void OnDashboardTapped(object? sender, TappedEventArgs e)
    {
        if (CurrentTab == "Dashboard") return;
        await AnimatePress(DashboardIndicator);
        await Shell.Current.GoToAsync("//DashboardPage");
    }

    private async void OnHistoryTapped(object? sender, TappedEventArgs e)
    {
        if (CurrentTab == "History") return;
        await AnimatePress(HistoryIndicator);
        await Shell.Current.GoToAsync("//HistoryPage");
    }

    private async void OnFriendsTapped(object? sender, TappedEventArgs e)
    {
        if (CurrentTab == "Friends") return;
        await AnimatePress(FriendsIndicator);
        await Shell.Current.GoToAsync("//FriendsPage");
    }

    private async void OnAchievementsTapped(object? sender, TappedEventArgs e)
    {
        if (CurrentTab == "Achievements") return;
        await AnimatePress(AchievementsIndicator);
        await Shell.Current.GoToAsync("//AchievementsPage");
    }

    private async void OnProfileTapped(object? sender, TappedEventArgs e)
    {
        if (CurrentTab == "Profile") return;
        await AnimatePress(ProfileIndicator);
        await Shell.Current.GoToAsync("//ProfilePage");
    }

    private static async Task AnimatePress(View target)
    {
        await target.ScaleTo(0.85, 60, Easing.CubicIn);
        await target.ScaleTo(1.0, 100, Easing.CubicOut);
    }
}
