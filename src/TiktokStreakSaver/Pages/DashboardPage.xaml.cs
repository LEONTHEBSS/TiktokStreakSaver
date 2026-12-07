using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Models;
using TiktokStreakSaver.Services;
using TiktokStreakSaver.Services.Storage;
using TiktokStreakSaver.Views;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class DashboardPage : ContentPage
{
    private readonly SettingsService _settingsService;
    private readonly SessionService _sessionService;
#if ANDROID
    private readonly UpdateService _updateService;
    private bool _isCheckingForUpdates = false;
#endif
    private bool _isAppInForeground = false;
    private bool _suppressMessagePersist;
    private bool _messageSettingsLoaded;
    private string _messageDraft = string.Empty;
    private IDispatcherTimer? _statusTimer;
    private readonly NormalProgressDrawable _normalProgressDrawable;
    private string _lastLiveLogText = string.Empty;
    private string _storiesSignature = string.Empty;
    private static bool _introShown;
    private int _suggestionMood;
    private int _suggestionPage;
    private const string CelebratedRunKey = "ui_celebrated_run";

    public DashboardPage()
    {
        InitializeComponent();
        _settingsService = new SettingsService();
        _sessionService = new SessionService();
#if ANDROID
        _updateService = new UpdateService();
#endif

        _normalProgressDrawable = new NormalProgressDrawable();
        OverviewProgressGraphicsView.Drawable = _normalProgressDrawable;
    }

    private void OnSessionStateChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await RefreshSessionUiAsync();
            ApplyMessageEditorMode(GetIsRunInProgress());
        });
    }

    private static bool GetIsRunInProgress()
    {
#if ANDROID
        return TiktokStreakSaver.Platforms.Android.Services.StreakService.IsRunning;
#elif IOS
        return Platforms.iOS.Services.IosStreakRunner.IsRunning;
#else
        return false;
#endif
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
        if (Preferences.Default.ContainsKey(ManualRunKey))
            WatchManualRun(new DateTime(Preferences.Default.Get(ManualRunKey, 0L)));
        _isAppInForeground = true;
        SessionState.Changed -= OnSessionStateChanged;
        SessionState.Changed += OnSessionStateChanged;

#if IOS
        PullToRefreshHintLabel.IsVisible = false;
        NextRunTitleLabel.Text = "Automation";
#endif

        await PlayIntroAsync();
        if (!_isAppInForeground) return;

        FlameOrb.Start();
        Motion.ResetCount(OverviewSentLabel);
        Motion.ResetCount(OverviewSuccessLabel);
        Motion.ResetCount(OverviewRemainingLabel);
        _storiesSignature = string.Empty;
        BuildSuggestions();

        _ = Motion.EnterAsync(ControlDockBorder, 24);
        _ = Motion.StaggerAsync(LobbyStack);
        await Motion.StaggerAsync(ContentStack);
        await ShowTutorialAsync();
        if (!_isAppInForeground) return;

        GreetingLabel.Text = $"Hi, {_sessionService.GetDisplayName()}";

        LoadProfilePhoto();
        await RefreshSessionUiAsync();
        LoadSettings();
        UpdateStatus();

        await EvaluatePermissionsAsync();
        if (!_isAppInForeground) return;

        if (_statusTimer == null)
        {
            _statusTimer = Dispatcher.CreateTimer();
            _statusTimer.Interval = TimeSpan.FromSeconds(1);
            _statusTimer.Tick += OnStatusTimerTick;
        }
        _statusTimer.Start();
        OnStatusTimerTick(null, EventArgs.Empty);

        _ = CheckStartupPopupAsync();
    }

    protected override void OnDisappearing()
    {
        if (MessageEditor.IsFocused)
            MessageEditor.Unfocus();

        PersistMessageText();
        base.OnDisappearing();
        _isAppInForeground = false;
        FlameOrb.Stop();
        Confetti.Stop();
        SessionState.Changed -= OnSessionStateChanged;
        if (_statusTimer != null)
        {
            _statusTimer.Stop();
            _statusTimer.Tick -= OnStatusTimerTick;
            _statusTimer = null;
        }
    }

    private async Task PlayIntroAsync()
    {
        if (_introShown) return;
        _introShown = true;
        if (!ThemeService.EffectsEnabled) return;

        var intro = new IntroView();
        LobbyScene.IsVisible = false;
        PageRoot.Children.Add(intro);
        await intro.PlayAsync();
        PageRoot.Children.Remove(intro);
        LobbyScene.IsVisible = true;
    }

    private async Task ShowTutorialAsync()
    {
        if (Preferences.Default.Get(TutorialView.SeenKey, false) || PageRoot.Children.OfType<TutorialView>().Any()) return;

        var tutorial = new TutorialView();
        PageRoot.Children.Add(tutorial);
        await tutorial.PlayAsync();
        PageRoot.Children.Remove(tutorial);
    }

    private void BuildSuggestions()
    {
        MoodRow.Children.Clear();
        for (int i = 0; i < MessageSuggestions.Moods.Length; i++)
        {
            int mood = i;
            var chip = new Button
            {
                Text = MessageSuggestions.Moods[i],
                Style = (Style)Application.Current!.Resources[mood == _suggestionMood ? "PrimaryButton" : "SecondaryButton"],
                Margin = new Thickness(0, 0, 8, 8)
            };
            chip.Clicked += (_, _) =>
            {
                // Tapping the selected mood again shows other ideas.
                _suggestionPage = mood == _suggestionMood ? _suggestionPage + 3 : 0;
                _suggestionMood = mood;
                BuildSuggestions();
            };
            MoodRow.Children.Add(chip);
        }

        SuggestionList.Children.Clear();
        foreach (var text in MessageSuggestions.Get(_suggestionMood, _suggestionPage, DateTime.Now))
        {
            var label = new Label { Text = text, FontSize = 13, LineBreakMode = LineBreakMode.WordWrap };
            var item = new Border
            {
                Style = (Style)Application.Current!.Resources["ListItemBorder"],
                Content = label
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (!MessageEditor.IsEnabled) return;
                // OnMessageChanged persists the new text.
                MessageEditor.Text = text;
                _ = Motion.PopAsync(MessageEditorBorder);
                Toast.Show(this, "Message updated");
            };
            item.GestureRecognizers.Add(tap);
            SuggestionList.Children.Add(item);
        }
    }

    private void UpdateCountdown(bool isScheduled)
    {
#if IOS
        CountdownCard.IsVisible = false;
#else
        CountdownCard.IsVisible = isScheduled;
        if (!isScheduled) return;

        var nextRun = _settingsService.GetNextRunTime();
        var left = nextRun - DateTime.Now;
        if (left < TimeSpan.Zero) left = TimeSpan.Zero;

        CountdownTitleLabel.Text = left == TimeSpan.Zero ? "Send is due" : $"Next send at {nextRun:HH:mm}";
        CountdownHours.Text = ((int)left.TotalHours).ToString("00");
        CountdownMinutes.Text = left.Minutes.ToString("00");
        CountdownSeconds.Text = left.Seconds.ToString("00");
#endif
    }

    private void UpdateStories(List<FriendConfig> friends, HashSet<string> sentIds)
    {
        var signature = ThemeService.ThemeIndex + "|" + string.Join('|',
            friends.Select(f => $"{f.Id}:{f.DisplayName}:{f.Username}:{sentIds.Contains(f.Id)}"));
        if (signature == _storiesSignature) return;
        _storiesSignature = signature;

        StoriesRow.Children.Clear();
        foreach (var friend in friends.Take(30))
            StoriesRow.Children.Add(CreateStory(friend, sentIds.Contains(friend.Id)));
        StoriesScroll.IsVisible = friends.Count > 0;
    }

    private View CreateStory(FriendConfig friend, bool sent)
    {
        var name = string.IsNullOrWhiteSpace(friend.DisplayName) ? friend.Username : friend.DisplayName;
        name = (name ?? string.Empty).Trim().TrimStart('@');
        // First text element, so emoji names are not cut in half.
        var initial = name.Length == 0 ? "?" : System.Globalization.StringInfo.GetNextTextElement(name).ToUpperInvariant();

        Brush ring = sent
            ? new SolidColorBrush(GetThemeColor("SuccessDark", "#47D5A6"))
            : new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop(ThemeService.Primary, 0f),
                    new GradientStop(ThemeService.Accent, 1f)
                }
            };

        var avatar = new Border
        {
            WidthRequest = 58,
            HeightRequest = 58,
            StrokeThickness = 3,
            StrokeShape = new RoundRectangle { CornerRadius = 29 },
            BackgroundColor = GetThemeColor("SurfaceRaised", "#22222D"),
            Stroke = ring,
            Content = new Label
            {
                Text = initial,
                FontFamily = "InterBold",
                FontSize = 20,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        var story = new VerticalStackLayout { Spacing = 4, WidthRequest = 64 };
        var face = new Grid { WidthRequest = 58, HeightRequest = 58, HorizontalOptions = LayoutOptions.Center };
        face.Children.Add(avatar);
        if (sent)
        {
            face.Children.Add(new IconView
            {
                Icon = "check",
                Tint = GetThemeColor("SuccessDark", "#47D5A6"),
                WidthRequest = 20,
                HeightRequest = 20,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.End
            });
        }
        story.Children.Add(face);
        story.Children.Add(new Label
        {
            Text = name,
            FontSize = 11,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
            HorizontalTextAlignment = TextAlignment.Center,
            TextColor = GetThemeColor("TextSecondary", "#A6A7B5")
        });
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await Shell.Current.GoToAsync("//FriendsPage");
        story.GestureRecognizers.Add(tap);
        return story;
    }

    private void CelebrateNewSuccess(List<StreakRunResult> history)
    {
        var latest = history.OrderByDescending(r => r.RunTime).FirstOrDefault();
        long ticks = latest?.RunTime.Ticks ?? 0;
        long seen = Preferences.Default.Get(CelebratedRunKey, -1L);
        if (seen == ticks) return;
        Preferences.Default.Set(CelebratedRunKey, ticks);

        if (seen >= 0 && ticks > seen && latest is { Success: true }
            && DateTime.Now - latest.RunTime < TimeSpan.FromDays(1)
            && latest.FriendResults.Any(r => r.Success))
        {
            Confetti.Burst();
        }
    }

    private void LoadProfilePhoto()
    {
        var photoPath = _sessionService.GetProfileImagePath();
        if (!string.IsNullOrEmpty(photoPath) && System.IO.File.Exists(photoPath))
        {
            ProfileAvatarImage.Source = ImageSource.FromFile(photoPath);
            ProfileAvatarImage.IsVisible = true;
            ProfileAvatarEmoji.IsVisible = false;
            ProfileAvatarImage.Clip = new EllipseGeometry
            {
                Center = new Point(22, 22),
                RadiusX = 22,
                RadiusY = 22
            };
        }
        else
        {
            ProfileAvatarImage.IsVisible = false;
            ProfileAvatarEmoji.IsVisible = true;
        }
    }

    private void UpdateSessionIndicator(bool runReady)
    {
        MasterRunButton.IsEnabled = true;
        MasterRunButton.Opacity = 1.0;
        MasterRunButton.Text = runReady ? "Send now to all selected" : "Login Required";
    }

    private async Task RefreshSessionUiAsync()
    {
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        UpdateSessionIndicator(runReady);
    }

    private void OnStatusTimerTick(object? sender, EventArgs e)
    {
        bool isRunning = GetIsRunInProgress();
        RunButtonsContainer.IsVisible = !isRunning;
        StopServiceButton.IsVisible = isRunning;

        ApplyMessageEditorMode(isRunning);

        UpdateStatus();
        _ = UpdateLiveLogsAsync(isRunning);
    }

    private async Task UpdateLiveLogsAsync(bool isRunning)
    {
        List<string> logs;
#if ANDROID
        logs = TiktokStreakSaver.Platforms.Android.Services.StreakService.GetLogs();
#elif IOS
        logs = Platforms.iOS.Services.IosRunLogStore.GetRecentLines(35);
#else
        logs = new List<string>();
#endif

        var text = string.Join(Environment.NewLine, logs.TakeLast(35));
        LiveLogPanel.IsVisible = isRunning && !string.IsNullOrWhiteSpace(text);
        if (string.Equals(text, _lastLiveLogText, StringComparison.Ordinal))
            return;

        _lastLiveLogText = text;
        LiveLogLabel.Text = text;
        if (!LiveLogPanel.IsVisible)
            return;

        await Task.Delay(50);
        if (LiveLogPanel.IsVisible)
            await LiveLogScrollView.ScrollToAsync(LiveLogLabel, ScrollToPosition.End, false);
    }

    private void PersistMessageText()
    {
        if (_suppressMessagePersist)
            return;

        var text = _messageDraft;
        if (string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(MessageEditor.Text))
            text = MessageEditor.Text;

        _settingsService.SetMessageText(text ?? string.Empty);
    }

    private void SetMessageEditorText(string text)
    {
        _messageDraft = text;

        if (string.Equals(MessageEditor.Text, text, StringComparison.Ordinal))
            return;

        _suppressMessagePersist = true;
        try
        {
            MessageEditor.Text = text;
        }
        finally
        {
            _suppressMessagePersist = false;
        }
    }

    private void ApplyMessageEditorMode(bool isRunning)
    {
        var isRandomized = _settingsService.GetRandomizeNormalMessages();
        CustomMessagePanel.IsVisible = !isRandomized;
        RandomizeModeHint.IsVisible = isRandomized;
        MessageEditor.IsEnabled = !isRunning && !isRandomized;
        MessageEditor.Opacity = isRunning ? 0.6 : 1.0;
    }

    private static string NormalizeVersion(string raw)
        => raw.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? raw.Substring(1) : raw;

    private async Task CheckStartupPopupAsync()
    {
#if ANDROID
        if (_isCheckingForUpdates) return;
        _isCheckingForUpdates = true;
#endif
        try
        {
            if (!_isAppInForeground) return;
            if (Navigation.ModalStack.Any(p => p is AboutPopupPage)) return;

            if (Navigation.ModalStack.Any(p => p is WelcomePage)) return;
            if (!Preferences.Default.Get(WelcomePage.SeenKey, false) && !_sessionService.IsSessionValid())
            {
                await Navigation.PushModalAsync(new WelcomePage());
                return;
            }

            string currentVersion = NormalizeVersion(AppInfo.Current.VersionString);

#if ANDROID
            bool updateJustInstalled = Preferences.Default.Get("UpdateJustInstalled", false);
            if (updateJustInstalled)
            {
                Preferences.Default.Remove("UpdateJustInstalled");
                Preferences.Default.Set("LastAppVersionSeen", currentVersion);
                _isCheckingForUpdates = false;
                await CheckUpdateOnlyAsync();
                return;
            }
#endif

            string lastAppSeen = NormalizeVersion(Preferences.Default.Get("LastAppVersionSeen", string.Empty));
            if (string.IsNullOrEmpty(lastAppSeen) || lastAppSeen != currentVersion)
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                    await Navigation.PushModalAsync(new AboutPopupPage(
                        "Welcome to Streak Saver", currentVersion, string.Empty, false)));
                return;
            }

#if ANDROID
            _isCheckingForUpdates = false;
            await CheckUpdateOnlyAsync();
#endif
        }
        catch { }
#if ANDROID
        finally { _isCheckingForUpdates = false; }
#endif
    }

#if ANDROID
    private async Task CheckUpdateOnlyAsync()
    {
        if (_isCheckingForUpdates) return;
        _isCheckingForUpdates = true;
        try
        {
            if (!_isAppInForeground) return;
            if (Navigation.ModalStack.Any(p => p is AboutPopupPage)) return;

            string currentVersion = NormalizeVersion(AppInfo.Current.VersionString);
            string lastRemoteSeen = NormalizeVersion(Preferences.Default.Get("LastRemoteVersionSeen", string.Empty));

            var updateCheck = await _updateService.CheckForUpdatesAsync();
            if (updateCheck == null || !updateCheck.HasUpdate) return;

            string remoteVersion = NormalizeVersion(updateCheck.LatestVersion);
            if (remoteVersion == lastRemoteSeen || remoteVersion == currentVersion) return;
            if (Navigation.ModalStack.Any(p => p is AboutPopupPage)) return;

            await MainThread.InvokeOnMainThreadAsync(async () =>
                await Navigation.PushModalAsync(new AboutPopupPage(
                    "Update Available!", remoteVersion, updateCheck.Changelog, true, updateCheck.ApkDownloadUrl)));
        }
        catch { }
        finally { _isCheckingForUpdates = false; }
    }
#endif

    private void LoadSettings()
    {
        if (!_messageSettingsLoaded)
        {
            SetMessageEditorText(_settingsService.GetMessageText());
            _messageSettingsLoaded = true;
        }

        ApplyMessageEditorMode(GetIsRunInProgress());
    }

    private void UpdateStatus()
    {
        var isScheduled = _settingsService.IsAutomationActive();
        var lastRun = _settingsService.GetLastRunTime();
        if (lastRun.HasValue)
        {
            var timeSince = DateTime.Now - lastRun.Value;
            if (timeSince.TotalMinutes < 60) LastRunLabel.Text = $"{(int)timeSince.TotalMinutes} minutes ago";
            else if (timeSince.TotalHours < 24) LastRunLabel.Text = $"{(int)timeSince.TotalHours} hours ago";
            else LastRunLabel.Text = lastRun.Value.ToString("MMM dd, HH:mm");
        }
        else LastRunLabel.Text = "Never";

        if (isScheduled)
        {
#if IOS
            NextRunTitleLabel.Text = "Automation";
            NextRunLabel.Text = "Shortcuts app";
#else
            NextRunLabel.Text = FormatNextRun(_settingsService.GetNextRunTime());
#endif
        }
#if IOS
        else
        {
            NextRunTitleLabel.Text = "Automation";
            NextRunLabel.Text = "Set up in Settings";
        }
#else
        else NextRunLabel.Text = "Not scheduled";
#endif

        var history = _settingsService.GetRunHistory();
        var currentEnabledFriends = _settingsService.GetEnabledFriends();
        var enabledIds = currentEnabledFriends.Select(friend => friend.Id).ToHashSet(StringComparer.Ordinal);
        var todayRuns = history
            .Where(result => result.RunTime.Date == DateTime.Today)
            .OrderByDescending(result => result.RunTime)
            .ToList();
        var todayResults = todayRuns
            .SelectMany(result => result.FriendResults)
            .Where(result => enabledIds.Contains(result.FriendId))
            .ToList();

        bool ranToday = todayRuns.Count > 0;

        int sentToday = todayResults
            .Where(result => result.Success)
            .Select(result => result.FriendId)
            .Distinct(StringComparer.Ordinal)
            .Count();
        int successPercent = 0;
        int attemptedToday = todayResults
            .Select(result => result.FriendId)
            .Distinct(StringComparer.Ordinal)
            .Count();
        if (attemptedToday > 0)
        {
            successPercent = (int)((double)sentToday / attemptedToday * 100);
        }

        int remainingToday = Math.Max(0, currentEnabledFriends.Count - sentToday);
        string progressText = $"{sentToday}/{currentEnabledFriends.Count}";
        float progressFraction = currentEnabledFriends.Count > 0 ? (float)sentToday / currentEnabledFriends.Count : 0f;

        Motion.CountTo(OverviewSentLabel, sentToday);
        if (ranToday)
        {
            Motion.CountTo(OverviewSuccessLabel, successPercent, "%");
        }
        else
        {
            Motion.ResetCount(OverviewSuccessLabel);
            OverviewSuccessLabel.Text = "--";
        }
        Motion.CountTo(OverviewRemainingLabel, remainingToday);

        UpdateCountdown(isScheduled);
        UpdateStories(currentEnabledFriends, todayResults
            .Where(result => result.Success)
            .Select(result => result.FriendId)
            .ToHashSet(StringComparer.Ordinal));
        FlameOrb.SetStreak(AchievementService.GetSummary(_settingsService, history).CurrentStreak);
        CelebrateNewSuccess(history);

        OverviewProgressLabel.Text = progressText;
        _normalProgressDrawable.Progress = progressFraction;
        _normalProgressDrawable.IsDarkTheme = Application.Current?.RequestedTheme == AppTheme.Dark;
        OverviewProgressGraphicsView.Invalidate();

#if ANDROID
        RetryFailedButton.IsVisible = GetRetryableFailedFriendIds(history, currentEnabledFriends).Count > 0;
#else
        RetryFailedButton.IsVisible = false;
#endif
    }

    private static List<string> GetRetryableFailedFriendIds(
        IEnumerable<StreakRunResult> history,
        IEnumerable<FriendConfig> enabledFriends)
    {
        var enabledIds = enabledFriends
            .Select(friend => friend.Id)
            .ToHashSet(StringComparer.Ordinal);
        var latestByFriend = new Dictionary<string, FriendMessageResult>(StringComparer.Ordinal);

        foreach (var result in history
                     .Where(result => result.RunTime.Date == DateTime.Today)
                     .OrderByDescending(result => result.RunTime)
                     .SelectMany(result => result.FriendResults))
        {
            if (!string.IsNullOrWhiteSpace(result.FriendId) && enabledIds.Contains(result.FriendId))
                latestByFriend.TryAdd(result.FriendId, result);
        }

        return latestByFriend
            .Where(pair => !pair.Value.Success)
            .Select(pair => pair.Key)
            .ToList();
    }

    /// <summary>
    /// Human-readable next-run label.
    /// Imminent runs use a relative phrasing ("Now", "In 12 minutes"); future runs are anchored to
    /// the calendar day ("Today at 09:00", "Tomorrow at 09:00", "Wed, May 14 at 09:00") so the
    /// fixed-daily-schedule mode reads naturally even when the next run is up to a day away.
    /// </summary>
    private static string FormatNextRun(DateTime nextRun)
    {
        var now = DateTime.Now;
        var timeUntil = nextRun - now;

        if (timeUntil.TotalSeconds < 30)
            return "Now";
        if (timeUntil.TotalMinutes < 1)
            return "In <1 min";
        if (timeUntil.TotalMinutes < 60)
            return $"In {(int)timeUntil.TotalMinutes} min";

        var time = nextRun.ToString("HH:mm");
        var nextDate = nextRun.Date;
        var today = now.Date;

        if (nextDate == today)
            return $"Today at {time}";
        if (nextDate == today.AddDays(1))
            return $"Tomorrow at {time}";

        return nextRun.ToString("ddd, MMM dd") + $" at {time}";
    }

    private void OnMessageChanged(object? sender, TextChangedEventArgs e)
    {
        if (_suppressMessagePersist)
            return;

        _messageDraft = e.NewTextValue ?? string.Empty;
        _settingsService.SetMessageText(_messageDraft);
    }

    private void OnMessageUnfocused(object? sender, FocusEventArgs e)
    {
        _messageDraft = MessageEditor.Text ?? _messageDraft;
        PersistMessageText();
    }

    private void OnMessageCompleted(object? sender, EventArgs e)
    {
        _messageDraft = MessageEditor.Text ?? _messageDraft;
        PersistMessageText();
    }

    private const string ManualRunKey = "manual_run_since";
    private IDispatcherTimer? _manualRunTimer;

    /// <summary>Remembers a manual run and shows each friend's result once it is in the history.</summary>
    private void WatchManualRun(DateTime since)
    {
        Preferences.Default.Set(ManualRunKey, since.Ticks);
        if (_manualRunTimer == null)
        {
            _manualRunTimer = Dispatcher.CreateTimer();
            _manualRunTimer.Interval = TimeSpan.FromSeconds(3);
            _manualRunTimer.Tick += async (_, _) => await ShowManualResultsAsync();
        }
        _manualRunTimer.Start();
    }

    private async Task ShowManualResultsAsync()
    {
        var ticks = Preferences.Default.Get(ManualRunKey, 0L);
        if (ticks == 0) { _manualRunTimer?.Stop(); return; }

        var run = _settingsService.GetRunHistory().FirstOrDefault(r => r.RunTime >= new DateTime(ticks).AddSeconds(-5));
#if ANDROID
        if (TiktokStreakSaver.Platforms.Android.Services.StreakService.IsRunning) return;
#endif
        if (run == null) return;

        Preferences.Default.Remove(ManualRunKey);
        _manualRunTimer?.Stop();
        var he = Services.Loc.Hebrew;
        var lines = run.FriendResults.Select(r => r.Success
            ? $"✓ {r.Username}"
            : $"✗ {r.Username}: {r.ErrorMessage}");
        var body = run.FriendResults.Count > 0
            ? string.Join("\n", lines)
            : run.ErrorMessage ?? (he ? "לא היה למי לשלוח." : "Nobody needed a message.");
        UpdateStatus();
        await DisplayAlert(
            he ? $"נשלחו {run.FriendResults.Count(r => r.Success)} מתוך {run.FriendResults.Count}"
               : $"Sent {run.FriendResults.Count(r => r.Success)} of {run.FriendResults.Count}",
            body, he ? "סגירה" : "Close");
    }

    private async void OnMasterRunClicked(object? sender, EventArgs e)
    {
        if (!PlatformSupport.CanSend)
        {
            await DisplayAlert($"Not available on {PlatformSupport.PlatformName}", PlatformSupport.TikTokNotReady, "OK");
            return;
        }
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        UpdateSessionIndicator(runReady);
        if (!runReady)
        {
            await Navigation.PushAsync(new LoginPage());
            return;
        }

        var friends = _settingsService.GetEnabledFriends();
        if (friends.Count == 0)
        {
            await DisplayAlert("No Friends", "Please add at least one friend before running.", "OK");
            return;
        }

        var he = Services.Loc.Hebrew;
        var confirm = await DisplayAlert(
            he ? "שליחה לכל הנבחרים" : "Send to all selected",
            he ? $"הודעת הרצף תישלח ל-{friends.Count} נבחרים. מי שכבר קיבל היום ידולג. להמשיך?"
               : $"This will send your streak message to {friends.Count} selected (anyone already messaged today is skipped). Continue?",
            he ? "שליחה" : "Send", he ? "ביטול" : "Cancel");
        if (!confirm) return;

        _messageDraft = MessageEditor.Text ?? _messageDraft;
        PersistMessageText();

#if ANDROID
        bool permissionGranted = await RequestNotificationPermission();
        if (!permissionGranted) return;

        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        bool started = TiktokStreakSaver.Platforms.Android.StreakScheduler.RunNow(context);
        if (started)
        {
            Toast.Show(this, "Run started. Progress is in the notification.", "bolt");
            WatchManualRun(DateTime.Now);
            UpdateStatus();
        }
        else
        {
            await DisplayAlert("Already Running",
                "A run is already in progress, or Android did not allow the background service to start. " +
                "Wait for the current run to finish, or open the app again and retry.", "OK");
        }
#elif IOS
        await Platforms.iOS.Services.IosNotificationService.RequestPermissionAsync();

        var result = await Platforms.iOS.Services.IosStreakRunner.RunNowAsync(manual: true);
        await ShowIosRunResultAsync(result);
        UpdateStatus();
#else
        await DisplayAlert("Info", "This feature is only available on Android", "OK");
#endif
    }

    private async void OnRetryFailedClicked(object? sender, EventArgs e)
    {
#if ANDROID
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        UpdateSessionIndicator(runReady);
        if (!runReady)
        {
            await Navigation.PushAsync(new LoginPage());
            return;
        }

        var failedIds = GetRetryableFailedFriendIds(
            _settingsService.GetRunHistory(),
            _settingsService.GetEnabledFriends());
        if (failedIds.Count == 0)
        {
            RetryFailedButton.IsVisible = false;
            await DisplayAlert("Nothing to Retry", "There are no enabled failed targets from today.", "OK");
            return;
        }

        var confirm = await DisplayAlert(
            "Retry Failed",
            $"Retry {failedIds.Count} failed target{(failedIds.Count == 1 ? string.Empty : "s")} now?",
            "Retry",
            "Cancel");
        if (!confirm)
            return;

        if (!await RequestNotificationPermission())
            return;

        _messageDraft = MessageEditor.Text ?? _messageDraft;
        PersistMessageText();

        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        bool started = TiktokStreakSaver.Platforms.Android.StreakScheduler.RunFailedTargets(context, failedIds);
        if (started)
        {
            Toast.Show(this, "Retry started. Progress is in the notification.", "bolt");
            UpdateStatus();
        }
        else
        {
            await DisplayAlert("Already Running",
                "A run is already in progress, no retry targets remain, or Android did not allow the background service to start. " +
                "Wait for the current run to finish, or open the app again and retry.", "OK");
        }
#else
        await DisplayAlert("Unavailable", PlatformSupport.TikTokNotReady, "OK");
#endif
    }

    private void OnStopServiceClicked(object? sender, EventArgs e)
    {
#if ANDROID
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        TiktokStreakSaver.Platforms.Android.StreakScheduler.StopService(context);
#endif
    }

    private async void OnRefreshing(object? sender, EventArgs e)
    {
        GreetingLabel.Text = $"Hi, {_sessionService.GetDisplayName()}";
        LoadProfilePhoto();
        await RefreshSessionUiAsync();
        LoadSettings();
        UpdateStatus();
        await EvaluatePermissionsAsync();
#if ANDROID
        await CheckUpdateOnlyAsync();
#endif
        MainRefreshView.IsRefreshing = false;
    }

    private async Task EvaluatePermissionsAsync()
    {
#if IOS
        var authRequired = AppStorageProvider.Current.GetBool(AppConstants.AuthRequiredKey);
        if (authRequired && _sessionService.IsSessionValid())
        {
            PermissionsPanel.IsVisible = true;
            BtnNotification.IsVisible = false;
            BtnExactAlarm.IsVisible = false;
            BtnBatteryOpt.IsVisible = false;
        }
        else
        {
            PermissionsPanel.IsVisible = false;
        }
        await Platforms.iOS.Services.IosNotificationService.RequestPermissionAsync();
#elif ANDROID
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        bool exactAlarmGranted = TiktokStreakSaver.Platforms.Android.StreakScheduler.CanScheduleExactAlarms(context);
        bool batteryOptGranted = TiktokStreakSaver.Platforms.Android.StreakScheduler.IsIgnoringBatteryOptimizations(context);
        bool notificationGranted = true;
        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Tiramisu)
        {
            var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
            notificationGranted = (status == PermissionStatus.Granted);
        }
        BtnExactAlarm.IsVisible = !exactAlarmGranted;
        BtnBatteryOpt.IsVisible = !batteryOptGranted;
        BtnNotification.IsVisible = !notificationGranted;
        PermissionsPanel.IsVisible = !exactAlarmGranted || !batteryOptGranted || !notificationGranted;
#else
        await Task.CompletedTask;
        PermissionsPanel.IsVisible = false;
#endif
    }

    private void OnRequestExactAlarmClicked(object? sender, EventArgs e)
    {
#if ANDROID
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        TiktokStreakSaver.Platforms.Android.StreakScheduler.RequestExactAlarmPermission(context);
#endif
    }

    private async void OnRequestBatteryOptimizationClicked(object? sender, EventArgs e)
    {
#if ANDROID
        var he = Services.Loc.Hebrew;
        if (!await DisplayAlert(
                he ? "הגבלות סוללה" : "Battery restrictions",
                VendorBatteryGuide(DeviceInfo.Current.Manufacturer, he),
                he ? "פתיחת ההגדרה" : "Open setting", he ? "סגירה" : "Close"))
            return;
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        TiktokStreakSaver.Platforms.Android.StreakScheduler.RequestBatteryOptimizationExemption(context);
#endif
    }

    private static string VendorBatteryGuide(string maker, bool he)
    {
        var m = maker.ToLowerInvariant();
        var steps = m switch
        {
            "samsung" => he ? "הגדרות > סוללה > מגבלות שימוש ברקע: הוציאו את Streak Saver מאפליקציות בשינה."
                            : "Settings > Battery > Background usage limits: remove Streak Saver from sleeping apps.",
            "xiaomi" or "redmi" or "poco" => he ? "פרטי האפליקציה: הפעילו הפעלה אוטומטית, ובחיסכון בסוללה בחרו ללא הגבלות."
                            : "App info: turn on Autostart, and set Battery saver to No restrictions.",
            "huawei" or "honor" => he ? "הגדרות > סוללה > הפעלת אפליקציות: עברו לניהול ידני והפעילו את שלושת המתגים."
                            : "Settings > Battery > App launch: manage manually and enable all three switches.",
            "oppo" or "realme" or "oneplus" or "vivo" => he ? "פרטי האפליקציה > סוללה: אפשרו פעילות ברקע והפעלה אוטומטית."
                            : "App info > Battery: allow background activity and auto-launch.",
            _ => he ? "פרטי האפליקציה > סוללה: בחרו ללא הגבלות."
                    : "App info > Battery: choose Unrestricted."
        };
        var intro = he ? "כדי שהשליחה לא תיעצר ברקע, אשרו את ההחרגה. בנוסף:"
                       : "So sending is not stopped in the background, allow the exemption. Also:";
        return $"{intro}\n\n{maker}: {steps}";
    }

    private async void OnRequestNotificationClicked(object? sender, EventArgs e)
    {
        await RequestNotificationPermission();
        await EvaluatePermissionsAsync();
    }

    private async Task<bool> RequestNotificationPermission()
    {
#if ANDROID
        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Tiramisu)
        {
            var status = await Permissions.RequestAsync<Permissions.PostNotifications>();
            if (status != PermissionStatus.Granted)
            {
                await DisplayAlert("Permission Required", "Notification permission is required to show status while sending streaks.", "OK");
                return false;
            }
        }
#else
        await Task.CompletedTask;
#endif
        return true;
    }

#if IOS
    private async Task ShowIosRunResultAsync(Platforms.iOS.Services.IosRunResult result)
    {
        var (title, message) = result.Status switch
        {
            Platforms.iOS.Services.IosRunStatus.Completed =>
                ("Done", result.Message ?? "Streak run finished."),
            Platforms.iOS.Services.IosRunStatus.AlreadyRunning =>
                ("Already Running", result.Message ?? "A streak run is already in progress."),
            Platforms.iOS.Services.IosRunStatus.NoCookies =>
                ("Login Required", result.Message ?? "Sign in to TikTok again."),
            Platforms.iOS.Services.IosRunStatus.Offline =>
                ("Offline", result.Message ?? "No network connection."),
            Platforms.iOS.Services.IosRunStatus.NoFriendsDue =>
                ("No Friends Due", result.Message ?? "No friends need a message today."),
            Platforms.iOS.Services.IosRunStatus.TimedOut =>
                ("Timed Out", result.Message ?? "The streak run timed out."),
            Platforms.iOS.Services.IosRunStatus.EngineMissing =>
                ("Unavailable", result.Message ?? "Native streak engine is missing."),
            _ =>
                ("Run Failed", result.Message ?? "Streak run failed.")
        };

        if ((result.Status is Platforms.iOS.Services.IosRunStatus.Failed
                or Platforms.iOS.Services.IosRunStatus.TimedOut)
            && !string.IsNullOrWhiteSpace(result.Details))
        {
            message = FormatIosRunAlertMessage(message, result.Details);
        }

        if (result.Status == Platforms.iOS.Services.IosRunStatus.NoCookies)
        {
            bool signIn = await DisplayAlert(title, message, "Sign In", "OK");
            if (signIn)
                await Navigation.PushAsync(new LoginPage());
            return;
        }

        await DisplayAlert(title, message, "OK");
    }

    private static string FormatIosRunAlertMessage(string primary, string details)
    {
        const int maxLength = 500;
        var combined = $"{primary}{Environment.NewLine}{Environment.NewLine}{details}";
        if (combined.Length <= maxLength)
            return combined;

        return combined[..(maxLength - 35)] + "… (see History → Export Logs)";
    }
#endif
}
