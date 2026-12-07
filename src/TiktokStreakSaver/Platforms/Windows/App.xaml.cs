namespace TiktokStreakSaver.WinUI;

public partial class App : MauiWinUIApplication
{
    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) => File.AppendAllText(
            Path.Combine(Path.GetTempPath(), "streaksaver-crash.log"), $"{DateTime.Now:o} {e.Exception}\n");
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
