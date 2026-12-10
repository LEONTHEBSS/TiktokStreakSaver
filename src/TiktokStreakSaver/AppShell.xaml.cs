namespace TiktokStreakSaver;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class AppShell : Shell
{
    public AppShell()
    {
        // The visual design is dark only.
        if (Application.Current != null)
            Application.Current.UserAppTheme = AppTheme.Dark;

        Services.ThemeService.Apply();

        InitializeComponent();

        Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
    }
}
