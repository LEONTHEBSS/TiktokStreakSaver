using TiktokStreakSaver.Models;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

/// <summary>Chat import: reads the nicknames in TikTok's chat list in a hidden WebView behind the UI.</summary>
public partial class MainWebPage
{
    private bool _importAfterLogin, _importing, _autoImportTried;

    private Task SignInAsync()
    {
        _importAfterLogin = true;
        return Navigation.PushAsync(new LoginPage());
    }

    private async Task AfterAppearingAsync()
    {
        if (!_session.IsSessionValid()) return;
        var firstTime = !_autoImportTried && _settings.GetFriendsList().Count == 0;
        if (!_importAfterLogin && !firstTime) return;
        _importAfterLogin = false;
        Emit("go", "friends");
        await RefreshChatsAsync();
    }

#if ANDROID
    private static bool RunInProgress => Platforms.Android.Services.StreakService.IsRunning;
#elif IOS
    private static bool RunInProgress => Platforms.iOS.Services.IosStreakRunner.IsRunning;
#endif

#if !ANDROID && !IOS
    private Task RefreshChatsAsync() => Task.CompletedTask;
#else
    private async Task RefreshChatsAsync()
    {
        if (_importing) return;
        if (RunInProgress)
        {
            Emit("toast", T("שליחה רצה כעת, נסו אחר כך", "A run is in progress, try later"));
            return;
        }
        if (!_session.IsSessionValid() || !TikTokWebViewHelper.HasValidSessionCookie())
        {
            await SignInAsync();
            return;
        }

        _importing = _autoImportTried = true;
        Emit("import", "start");
        var failed = true;
        var hidden = new WebView { InputTransparent = true };
        try
        {
            Emit("toast", T("מייבא את רשימת הצ׳אטים...", "Importing your chat list..."));
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var loaded = new TaskCompletionSource<bool>();
            hidden.Navigated += (_, _) => loaded.TrySetResult(true);
            _layout.Children.Insert(0, hidden);
            // the platform part: a TikTok messages page in the hidden view, and a way to run scripts in it
            var evaluate = await OpenTikTokMessagesAsync(hidden, cts.Token);
            await Task.WhenAny(loaded.Task, Task.Delay(TimeSpan.FromSeconds(25), cts.Token));
            await Task.Delay(3000, cts.Token);

            await evaluate(await TikTokPickerService.BuildScriptAsync("list"), cts.Token);
            TikTokPickerState? state = null;
            try
            {
                while (state is not { Done: true })
                {
                    await Task.Delay(1000, cts.Token);
                    state = TikTokPickerService.ParseState(
                        await evaluate(TikTokPickerService.PollScript, cts.Token)) ?? state;
                }
            }
            catch (System.OperationCanceledException) { }

            var added = Merge(state?.Items ?? []);
            failed = (state?.Items?.Count ?? 0) == 0 && _settings.GetFriendsList().Count == 0;
            Emit("state");
            Emit("toast", (state?.Items?.Count ?? 0) == 0
                ? T("לא הצלחנו לקרוא את רשימת הצ׳אטים", "Could not read the chat list")
                : T($"נוספו {added} צ׳אטים. סמנו למי לשלוח", $"Added {added} chats. Tick who to send to"));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Chat import: {ex}");
            Emit("toast", T("ייבוא הצ׳אטים נכשל", "Chat import failed"));
        }
        finally
        {
            _layout.Children.Remove(hidden);
            hidden.Handler?.DisconnectHandler();
            _importing = false;
            Emit("import", failed ? "fail" : "done");
        }
    }

    /// <summary>New chats are added unticked; existing entries are left as they are.</summary>
    private int Merge(IEnumerable<TikTokPickerEntry> entries)
    {
        lock (SettingsService.FriendWriteLock)
        {
            var friends = _settings.GetFriendsList();
            var added = 0;
            foreach (var entry in entries)
            {
                var name = TikTokPickerService.CleanText(entry.Name);
                // The sender compares exactly, so skip names that cleaning would alter.
                if (name.Length == 0 || name != entry.Name?.Trim()) continue;
                if (friends.Any(f => string.Equals(f.DisplayName?.Trim(), name, StringComparison.Ordinal))) continue;
                friends.Add(new FriendConfig { Username = name, DisplayName = name, MatchByName = true, IsEnabled = false });
                added++;
            }
            return added > 0 && !_settings.TrySaveFriendsList(friends, out _) ? 0 : added;
        }
    }

#endif

#if ANDROID
    private async Task<Func<string, CancellationToken, Task<string?>>> OpenTikTokMessagesAsync(WebView hidden, CancellationToken token)
    {
        while (hidden.Handler?.PlatformView is not Android.Webkit.WebView)
            await Task.Delay(100, token);
        var web = (Android.Webkit.WebView)hidden.Handler.PlatformView!;
        TikTokWebViewHelper.ConfigureAndroidWebView(web,
            _session.GetLoginUserAgent() ?? AppConstants.DesktopChromeUserAgent);
        web.LoadUrl(TikTokWebViewHelper.MessagesUrl + "?lang=en");
        return (script, t) => EvaluateAsync(web, script, t);
    }

    private static async Task<string?> EvaluateAsync(Android.Webkit.WebView web, string script, CancellationToken token)
    {
        var result = new JsResult();
        web.EvaluateJavascript(script, result);
        return await result.Task.WaitAsync(token);
    }

    private sealed class JsResult : Java.Lang.Object, Android.Webkit.IValueCallback
    {
        private readonly TaskCompletionSource<string?> _result = new();
        public Task<string?> Task => _result.Task;
        public void OnReceiveValue(Java.Lang.Object? value) => _result.TrySetResult(value?.ToString());
    }
#endif
}
