namespace TiktokStreakSaver;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
#if IOS
        if (!Services.Storage.AppStorageProvider.Current.GetBool(AppConstants.IosOnboardingCompleteKey))
            return new Window(new NavigationPage(new Pages.IosOnboardingPage()));
#endif
        Services.Loc.Hook(this);
        Services.UsageStreak.Touch();
        var window = new Window(new AppShell());
        Services.AppIconService.EnsureValid(window);
        window.Resumed += (_, _) => Services.UsageStreak.Touch();
        return window;
    }
}
