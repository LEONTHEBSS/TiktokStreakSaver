using System.ComponentModel;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public sealed class TikTokPickerRow : INotifyPropertyChanged
{
    private bool _isSelected;

    public TikTokPickerRow(TikTokCandidate candidate, bool alreadyAdded)
    {
        Candidate = candidate;
        CanSelect = !alreadyAdded;
        Title = candidate.Name.Length > 0 ? candidate.Name : candidate.Handle;
        var kind = candidate.IsGroup ? "Group" : $"@{candidate.Handle}";
        Subtitle = alreadyAdded ? $"{kind} • already added" : kind;
        Initial = System.Globalization.StringInfo.GetNextTextElement(Title).ToUpperInvariant();
        Avatar = candidate.AvatarUrl is { } url ? ImageSource.FromUri(new Uri(url)) : null;
    }

    public TikTokCandidate Candidate { get; }
    public bool CanSelect { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public string Initial { get; }
    public ImageSource? Avatar { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value || (value && !CanSelect))
                return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class TikTokPickerPage : ContentPage
{
    private readonly SettingsService _settingsService = new();
    private readonly List<TikTokPickerRow> _rows = new();
    private CancellationTokenSource? _loadCts;
    private TaskCompletionSource<bool>? _navigation;

    public TikTokPickerPage()
    {
        InitializeComponent();
        if (!PlatformSupport.CanUseTikTok)
        {
            StatusLabel.Text = PlatformSupport.TikTokNotReady;
            LoadChatsButton.IsEnabled = LoadFollowingButton.IsEnabled = false;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _loadCts?.Cancel();
        BlankWebView();
    }

    /// <summary>Stops any TikTok media. PauseTimers is avoided because it affects every WebView.</summary>
    private void BlankWebView()
    {
#if ANDROID
        if (PickerWebView.Handler?.PlatformView is Android.Webkit.WebView web)
            web.LoadUrl("about:blank");
#endif
    }

    private async void OnLoadChatsClicked(object? sender, EventArgs e) => await LoadAsync("chats");

    private async void OnLoadFollowingClicked(object? sender, EventArgs e) => await LoadAsync("following");

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        LoginButton.IsVisible = false;
        StatusLabel.Text = "Choose what to load.";
        await Navigation.PushAsync(new LoginPage());
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await Navigation.PopAsync();

    private void OnStopClicked(object? sender, EventArgs e) => _loadCts?.Cancel();

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        // App deep links (snssdk://, intent://) break the Android WebView.
        if (e.Url != null && !e.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase) &&
            !e.Url.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
            e.Cancel = true;
    }

    private void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Url?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true)
            _navigation?.TrySetResult(e.Result == WebNavigationResult.Success);
    }

    private void SetBusy(bool busy)
    {
        Busy.IsVisible = Busy.IsRunning = StopButton.IsVisible = busy;
        LoadChatsButton.IsEnabled = LoadFollowingButton.IsEnabled = !busy;
    }

    private async Task LoadAsync(string mode)
    {
#if ANDROID
        if (_loadCts != null)
            return;

        LoginButton.IsVisible = false;
        if (Platforms.Android.Services.StreakService.IsRunning)
        {
            StatusLabel.Text = "A streak run is in progress. Try again when it has finished.";
            return;
        }
        if (!TikTokWebViewHelper.HasValidSessionCookie())
        {
            ShowLoginRequired();
            return;
        }

        var cts = _loadCts = new CancellationTokenSource(TimeSpan.FromMinutes(6));
        _rows.Clear();
        ApplyFilter();
        SetBusy(true);
        StatusLabel.Text = "Opening TikTok...";

        // Latest progress, kept so that Stop or a timeout still shows what was found.
        TikTokPickerState? latest = null;
        try
        {
            var web = await GetWebViewAsync(cts.Token);
            await NavigateAsync(web, TikTokWebViewHelper.MessagesUrl + "?lang=en", cts.Token);

            if (mode == "following")
            {
                var account = await RunScriptAsync(web, "account", string.Empty, cts.Token, _ => { });
                ShowAccount(account.Account);
                var handle = account.Account?.Handle;
                if (!TikTokPickerService.IsValidHandle(handle))
                    throw new PickerException(account.Error is { Length: > 0 } code ? code : "no-account");

                await NavigateAsync(web, $"https://www.tiktok.com/@{handle}?lang=en", cts.Token);
                latest = await RunScriptAsync(web, "following", handle!, cts.Token, s => latest = s);
            }
            else
            {
                latest = await RunScriptAsync(web, "chats", string.Empty, cts.Token, s => latest = s);
            }

            ShowResults(latest, mode, interrupted: false);
        }
        catch (System.OperationCanceledException)
        {
            ShowResults(latest, mode, interrupted: true);
        }
        catch (PickerException ex)
        {
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"TikTok picker failed: {ex}");
            ShowError("script");
        }
        finally
        {
            _loadCts = null;
            cts.Dispose();
            SetBusy(false);
            BlankWebView();
        }
#else
        await Task.CompletedTask;
        StatusLabel.Text = "Picking from TikTok is only available on Android. Add friends manually.";
#endif
    }

    private void ShowLoginRequired()
    {
        StatusLabel.Text = "You are not logged in to TikTok, or the session expired.";
        LoginButton.IsVisible = true;
    }

    private void ShowError(string code)
    {
        if (code == "login")
        {
            ShowLoginRequired();
            return;
        }

        var reason = code switch
        {
            "load" => "TikTok did not load. Check your connection.",
            "blocked" => "TikTok is asking for a verification check.",
            "no-account" or "not-own-profile" => "Could not identify your own profile. Try 'Load my chats'.",
            "no-chat-list" => "No chat list was found. You may have no chats, or TikTok's page layout changed.",
            "no-following-button" or "no-following-list" => "Your following list could not be read. It may be empty, or TikTok's page layout changed.",
            _ => "TikTok's page did not behave as expected."
        };
        StatusLabel.Text = $"{reason} You can still add friends manually.";
    }

    private void ShowAccount(TikTokPickerAccount? account)
    {
        if (account == null || !TikTokPickerService.IsValidHandle(account.Handle))
            return;

        var name = TikTokPickerService.CleanText(account.Name);
        AccountLabel.Text = name.Length > 0 ? $"{name} (@{account.Handle})" : $"@{account.Handle}";
        if (TikTokPickerService.SafeAvatarUrl(account.Avatar) is { } url)
            AccountAvatar.Source = ImageSource.FromUri(new Uri(url));
        AccountRow.IsVisible = true;
    }

    private void ShowResults(TikTokPickerState? state, string mode, bool interrupted)
    {
        ShowAccount(state?.Account);
        var saved = _settingsService.GetFriendsList();
        _rows.Clear();
        var rejected = 0;
        foreach (var entry in (state?.Items ?? new()).Take(TikTokPickerService.MaxResults))
        {
            var candidate = TikTokPickerService.ToCandidate(entry);
            if (candidate == null)
            {
                rejected++;
                continue;
            }

            var row = new TikTokPickerRow(candidate, TikTokPickerService.IsAlreadyAdded(saved, candidate));
            row.PropertyChanged += (_, _) => UpdateAddButton();
            _rows.Add(row);
        }
        ApplyFilter();

        var error = state?.Error ?? string.Empty;
        if (_rows.Count == 0)
        {
            if (interrupted)
                StatusLabel.Text = "Stopped before anything was found.";
            else if (error.Length > 0)
                ShowError(error);
            else
                StatusLabel.Text = "Nothing could be identified. TikTok's page layout may have changed. You can still add friends manually.";
            return;
        }

        var text = $"Found {_rows.Count}.";
        var skipped = (state?.Skipped ?? 0) + rejected;
        if (skipped > 0)
            text += $" {skipped} could not be identified and were left out.";
        if (state?.Capped == true)
            text += mode == "chats"
                ? $" Stopped at the limit ({TikTokPickerService.MaxChats} chats)."
                : $" Stopped at the limit ({TikTokPickerService.MaxResults}).";
        if (interrupted || error.Length > 0)
            text += " Loading ended early, so the list may be incomplete.";
        StatusLabel.Text = text;
    }

    private IEnumerable<TikTokPickerRow> VisibleRows()
    {
        var query = SearchEntry.Text?.Trim().TrimStart('@') ?? string.Empty;
        return _rows.Where(r => query.Length == 0 ||
            r.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
            r.Candidate.Handle.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    private void ApplyFilter()
    {
        ResultsView.ItemsSource = VisibleRows().ToList();
        FilterRow.IsVisible = _rows.Count > 0;
        UpdateAddButton();
    }

    private void UpdateAddButton()
    {
        var count = _rows.Count(r => r.IsSelected);
        AddButton.IsEnabled = count > 0;
        AddButton.Text = count > 0 ? $"Add selected ({count})" : "Add selected";
    }

    private void OnSearchTextChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();

    /// <summary>Selects every row that matches the current search.</summary>
    private void OnSelectAllClicked(object? sender, EventArgs e)
    {
        foreach (var row in VisibleRows())
            row.IsSelected = true;
    }

    private void OnSelectNoneClicked(object? sender, EventArgs e)
    {
        foreach (var row in _rows)
            row.IsSelected = false;
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        var selected = _rows.Where(r => r.IsSelected).Select(r => r.Candidate).ToList();
        if (selected.Count == 0)
            return;

        AddButton.IsEnabled = false;
        if (!TikTokPickerService.TryAdd(_settingsService, selected, out var added, out var error))
        {
            await DisplayAlert("Could Not Save", error ?? "The list could not be saved on this device.", "OK");
            UpdateAddButton();
            return;
        }

        await DisplayAlert("Added", $"Added {added} to your list.", "OK");
        await Navigation.PopAsync();
    }

#if ANDROID
    private sealed class PickerException(string code) : Exception(code);

    private async Task<Android.Webkit.WebView> GetWebViewAsync(CancellationToken token)
    {
        for (var i = 0; i < 20; i++)
        {
            if (PickerWebView.Handler?.PlatformView is Android.Webkit.WebView web)
            {
                TikTokWebViewHelper.ConfigureAndroidWebView(web,
                    new SessionService().GetLoginUserAgent() ?? AppConstants.DesktopChromeUserAgent);
                web.Settings.MediaPlaybackRequiresUserGesture = true;
                // Timers are shared by all WebViews; make sure they are running.
                web.ResumeTimers();
                web.OnResume();
                return web;
            }
            await Task.Delay(100, token);
        }
        throw new PickerException("load");
    }

    private async Task NavigateAsync(Android.Webkit.WebView web, string url, CancellationToken token)
    {
        _navigation = new TaskCompletionSource<bool>();
        web.LoadUrl(url);

        // TikTok may never report the load as finished, so a timeout is not an error by itself.
        await Task.WhenAny(_navigation.Task, Task.Delay(TimeSpan.FromSeconds(25), token));
        token.ThrowIfCancellationRequested();
        await Task.Delay(3000, token);

        if (!Uri.TryCreate(web.Url, UriKind.Absolute, out var current) ||
            !(current.Host == "tiktok.com" || current.Host.EndsWith(".tiktok.com", StringComparison.OrdinalIgnoreCase)))
            throw new PickerException("load");
        if (current.AbsolutePath.StartsWith("/login", StringComparison.OrdinalIgnoreCase))
            throw new PickerException("login");
    }

    private async Task<TikTokPickerState> RunScriptAsync(Android.Webkit.WebView web, string mode, string ownHandle,
        CancellationToken token, Action<TikTokPickerState> onProgress)
    {
        await EvaluateAsync(web, await TikTokPickerService.BuildScriptAsync(mode, ownHandle), token);

        var missing = 0;
        try
        {
            while (true)
            {
                await Task.Delay(1000, token);
                // A streak run takes priority; stop reading and keep what we have.
                if (Platforms.Android.Services.StreakService.IsRunning)
                    throw new System.OperationCanceledException();

                var state = TikTokPickerService.ParseState(
                    await EvaluateAsync(web, TikTokPickerService.PollScript, token));
                if (state == null)
                {
                    // The page navigated away and took the script with it.
                    if (++missing >= 5)
                        throw new PickerException("script");
                    continue;
                }

                missing = 0;
                onProgress(state);
                if (state.Done)
                    return state;
                if (mode != "account")
                    StatusLabel.Text = $"Reading... {state.Items?.Count ?? 0} found";
            }
        }
        catch (System.OperationCanceledException)
        {
            web.EvaluateJavascript(TikTokPickerService.StopScript, null);
            throw;
        }
    }

    private static Task<string?> EvaluateAsync(Android.Webkit.WebView web, string script, CancellationToken token)
    {
        var callback = new ScriptCallback();
        web.EvaluateJavascript(script, callback);
        return callback.Result.WaitAsync(TimeSpan.FromSeconds(10), token);
    }

    private sealed class ScriptCallback : Java.Lang.Object, Android.Webkit.IValueCallback
    {
        private readonly TaskCompletionSource<string?> _result = new();
        public Task<string?> Result => _result.Task;
        public void OnReceiveValue(Java.Lang.Object? value) => _result.TrySetResult(value?.ToString());
    }
#endif
}
