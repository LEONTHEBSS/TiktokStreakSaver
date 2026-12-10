using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Models;
using TiktokStreakSaver.Services;
using TiktokStreakSaver.Views;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class HistoryPage : ContentPage
{
    private readonly SettingsService _settingsService;
    private readonly SuccessRateDrawable _chartDrawable;
    private bool _isExportingLogs = false;
    private readonly BarChartDrawable _weekDrawable = new();
    private readonly HeatmapDrawable _heatmapDrawable = new();
    private readonly FxTimer _growTimer;

    public HistoryPage()
    {
        InitializeComponent();
        _settingsService = new SettingsService();
        _chartDrawable = new SuccessRateDrawable();
        SuccessChartView.Drawable = _chartDrawable;
        WeekChartView.Drawable = _weekDrawable;
        HeatmapView.Drawable = _heatmapDrawable;
        _growTimer = new FxTimer(this, 33, GrowBars);
    }

    private Color GetThemeColor(string key, string fallbackHex = "#92979E")
    {
        if (Application.Current != null && Application.Current.Resources.TryGetValue(key, out var resource) && resource is Color color)
            return color;
        return Color.FromArgb(fallbackHex);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _weekDrawable.Grow = ThemeService.EffectsEnabled ? 0f : 1f;
        LoadStats();
        LoadHistory();
        if (_weekDrawable.Grow < 1f) _growTimer.Start();

        await Motion.StaggerAsync(ContentStack);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _growTimer.Stop();
        _weekDrawable.Grow = 1f;
    }

    private void GrowBars()
    {
        _weekDrawable.Grow = Math.Min(1f, _weekDrawable.Grow + 0.06f);
        WeekChartView.Invalidate();
        if (_weekDrawable.Grow >= 1f) _growTimer.Stop();
    }

    private void LoadCharts(List<StreakRunResult> history)
    {
        var perDay = history
            .GroupBy(r => r.RunTime.Date)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.FriendResults.Count(f => f.Success)));
        int[] Last(int days) => Enumerable.Range(0, days)
            .Select(i => perDay.GetValueOrDefault(DateTime.Today.AddDays(i - days + 1)))
            .ToArray();

        _weekDrawable.Values = Last(7);
        _weekDrawable.Labels = Enumerable.Range(0, 7)
            .Select(i => DateTime.Today.AddDays(i - 6).ToString("ddd"))
            .ToArray();
        WeekChartView.Invalidate();

        var month = Last(28);
        _heatmapDrawable.Values = month;
        HeatmapView.Invalidate();
        HeatmapSummaryLabel.Text = $"{month.Count(v => v > 0)} active days, {month.Sum()} messages (from the last 50 runs)";
    }

    private void OnRefreshing(object? sender, EventArgs e)
    {
        LoadStats();
        LoadHistory();
        MainRefreshView.IsRefreshing = false;
    }

    private void LoadStats()
    {
        var history = _settingsService.GetRunHistory();
        LoadCharts(history);

        int totalMessages = history.Sum(r => r.FriendResults?.Count ?? 0);
        int successMessages = history.Sum(r => r.FriendResults?.Count(f => f.Success) ?? 0);
        float rate = totalMessages > 0 ? (float)successMessages / totalMessages : 0;

        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        _chartDrawable.IsDarkTheme = isDark;
        _chartDrawable.SuccessRate = rate;
        _chartDrawable.RateText = totalMessages > 0 ? $"{(int)(rate * 100)}%" : "—";
        _chartDrawable.SubText = totalMessages > 0 ? "success" : "";
        SuccessChartView.Invalidate();

        if (history.Count > 0)
        {
            SuccessRateLabel.Text = totalMessages > 0
                ? $"{successMessages} of {totalMessages} messages successful"
                : $"{history.Count(r => r.Success)} of {history.Count} runs successful";
            TotalRunsLabel.Text = $"Last {Math.Min(history.Count, 50)} runs tracked";

            var lastRun = history.FirstOrDefault();
            if (lastRun != null && lastRun.Duration.HasValue)
            {
                var dur = lastRun.Duration.Value;
                if (dur.TotalSeconds < 1)
                {
                    AvgDurationLabel.Text = "Last run: < 1s";
                }
                else
                {
                    AvgDurationLabel.Text = dur.TotalMinutes >= 1
                        ? $"Last run: ~{(int)dur.TotalMinutes}m {dur.Seconds}s"
                        : $"Last run: ~{(int)dur.TotalSeconds}s";
                }
            }
            else
            {
                AvgDurationLabel.Text = "Last run: N/A";
            }
        }
        else
        {
            SuccessRateLabel.Text = "No data yet";
            TotalRunsLabel.Text = "";
            AvgDurationLabel.Text = "N/A";
        }
    }

    private void LoadHistory()
    {
        var allHistory = _settingsService.GetRunHistory();
        var itemsToRemove = HistoryContainer.Children.Where(c => c != NoHistoryLabel).ToList();
        foreach (var item in itemsToRemove) HistoryContainer.Children.Remove(item);
        NoHistoryLabel.IsVisible = allHistory.Count == 0;
        foreach (var run in allHistory) HistoryContainer.Children.Add(CreateHistoryView(run));
    }

    private string ShortenErrorMessage(string? originalMsg)
    {
        if (string.IsNullOrEmpty(originalMsg)) return "";
        if (originalMsg.Contains("login required", StringComparison.OrdinalIgnoreCase)) return "Login required";
        if (originalMsg.Contains("navigate to", StringComparison.OrdinalIgnoreCase)) return "Navigation failed";
        if (originalMsg.Contains("No network", StringComparison.OrdinalIgnoreCase)) return "No network";
        if (originalMsg.Contains("stopped by user", StringComparison.OrdinalIgnoreCase)) return "Stopped by user";
        if (originalMsg.Contains("WebView", StringComparison.OrdinalIgnoreCase)) return "WebView error";
        return originalMsg;
    }

    private View CreateHistoryView(StreakRunResult run)
    {
        var statusColor = run.Success ? GetThemeColor("SuccessDark", "#47D5A6") : GetThemeColor("ErrorDark", "#D94A4A");
        var border = new Border
        {
            Style = (Style)Application.Current!.Resources["ListItemBorder"],
            Margin = new Thickness(0, 4),
            Opacity = 0,
            TranslationY = 10
        };
        _ = border.FadeTo(1, 240, Easing.CubicOut);
        _ = border.TranslateTo(0, 0, 240, Easing.CubicOut);

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
            },
            ColumnSpacing = 12,
            VerticalOptions = LayoutOptions.Center
        };
        var statusDot = new Border
        {
            WidthRequest = 8,
            HeightRequest = 8,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            BackgroundColor = statusColor,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(4, 0)
        };
        grid.Children.Add(statusDot);
        var infoStack = new VerticalStackLayout { Spacing = 3 };
        infoStack.Children.Add(new Label { Text = run.RunTime.ToString("MMM dd, HH:mm"), FontSize = 15, FontFamily = Services.ThemeService.MediumFont });

        var successCount = run.FriendResults.Count(r => r.Success);
        var totalCount = run.FriendResults.Count;
        if (totalCount > 0)
        {
            var skippedCount = totalCount - successCount;
            if (skippedCount > 0)
            {
                var hStack = new HorizontalStackLayout { Spacing = 16 };
                var l1 = new Label { Text = $"{successCount}/{totalCount} sent", FontSize = 13 };
                l1.SetAppThemeColor(Label.TextColorProperty, GetThemeColor("TextSecondary"), GetThemeColor("TextSecondary"));
                var l2 = new Label { Text = $"{skippedCount} skipped", FontSize = 13 };
                l2.SetAppThemeColor(Label.TextColorProperty, GetThemeColor("TextSecondary"), GetThemeColor("TextSecondary"));
                hStack.Children.Add(l1);
                hStack.Children.Add(l2);
                infoStack.Children.Add(hStack);
            }
            else
            {
                var infoLabel = new Label { Text = $"{successCount}/{totalCount} messages sent", FontSize = 13 };
                infoLabel.SetAppThemeColor(Label.TextColorProperty, GetThemeColor("TextSecondary"), GetThemeColor("TextSecondary"));
                infoStack.Children.Add(infoLabel);
            }
        }
        else if (!string.IsNullOrEmpty(run.ErrorMessage))
        {
            var shortMsg = ShortenErrorMessage(run.ErrorMessage);
            infoStack.Children.Add(new Label { Text = shortMsg, FontSize = 12, TextColor = statusColor, LineBreakMode = LineBreakMode.TailTruncation });
        }

        Grid.SetColumn(infoStack, 1);
        grid.Children.Add(infoStack);
        border.Content = grid;
        return border;
    }

    private async void OnClearHistoryClicked(object? sender, EventArgs e)
    {
        var history = _settingsService.GetRunHistory();
        if (history.Count == 0 && !HasLogsToClear())
        {
            await DisplayAlert("Nothing to Clear", "There is no activity or log data to clear.", "OK");
            return;
        }

        bool confirm = await DisplayAlert(
            "Clear Activity",
            "This will clear run history and diagnostic logs from this device.",
            "Clear",
            "Cancel");
        if (!confirm)
            return;

        _settingsService.ClearRunHistory();
        AchievementService.Reset();
        ClearPlatformLogs();
        LoadHistory();
        LoadStats();
    }

    private static bool HasLogsToClear()
    {
#if ANDROID
        return TiktokStreakSaver.Platforms.Android.Services.StreakService.GetLogs().Count > 0;
#elif IOS
        return TiktokStreakSaver.Platforms.iOS.Services.IosRunLogStore.GetLogs().Count > 0;
#else
        return false;
#endif
    }

    private static void ClearPlatformLogs()
    {
#if ANDROID
        TiktokStreakSaver.Platforms.Android.Services.StreakService.ClearLogs();
#elif IOS
        TiktokStreakSaver.Platforms.iOS.Services.IosRunLogStore.Clear();
#endif
    }

    private async void OnExportLogsClicked(object? sender, EventArgs e)
    {
        if (_isExportingLogs) return;
        _isExportingLogs = true;
        try
        {
#if ANDROID
            var logs = TiktokStreakSaver.Platforms.Android.Services.StreakService.GetLogs();
#elif IOS
            var logs = TiktokStreakSaver.Platforms.iOS.Services.IosRunLogStore.GetLogs();
#else
            var logs = new List<string>();
#endif
            if (logs == null || logs.Count == 0)
            {
#if IOS
                var paths = string.Join(Environment.NewLine, TiktokStreakSaver.Platforms.iOS.Services.AppGroupPaths.GetAllRunLogsFilePaths());
                await DisplayAlert(
                    "Export Logs",
                    $"No logs to export.{Environment.NewLine}{Environment.NewLine}Checked paths:{Environment.NewLine}{paths}",
                    "OK");
#else
                await DisplayAlert("Export Logs", "No logs to export.", "OK");
#endif
                return;
            }
            var textContent = string.Join(Environment.NewLine, logs);
            var fileName = $"streak_logs_{DateTime.Now:yyyyMMdd_HHmm}.txt";
            var filePath = System.IO.Path.Combine(FileSystem.CacheDirectory, fileName);
            await System.IO.File.WriteAllTextAsync(filePath, textContent);
            await Share.Default.RequestAsync(new ShareFileRequest { Title = "Export System Logs", File = new ShareFile(filePath, "text/plain") });
        }
        catch (Exception ex) { await DisplayAlert("Export Failed", $"Could not export logs: {ex.Message}", "OK"); }
        finally { _isExportingLogs = false; }
    }
}
