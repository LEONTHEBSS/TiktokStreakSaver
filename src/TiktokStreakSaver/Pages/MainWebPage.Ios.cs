#if IOS
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundation;
using TiktokStreakSaver.Platforms.iOS.Services;
using TiktokStreakSaver.Services;
using UIKit;
using UserNotifications;
using WebKit;

namespace TiktokStreakSaver.Pages;

/// <summary>
/// iPhone side of the bundled HTML UI. Same bridge as on Android (js/bridge.js calls window.SSNative.call),
/// carried by a WKWebView script message handler. Sending runs through the native StreakEngine (IosStreakRunner).
/// </summary>
public partial class MainWebPage
{
    // Defines the Android interface name at page start and forwards each call to the "ssnative" handler.
    private const string IosShim =
        "window.SSNative={call:function(i,n,a){window.webkit.messageHandlers.ssnative.postMessage({id:i,name:n,args:a});}};";
    private const string ReminderId = "ss_daily_reminder";
    private bool _iosHooked;

    private void HookIos()
    {
        if (_iosHooked || _ui.Handler?.PlatformView is not WKWebView web) return;
        _iosHooked = true;
        var bg = UIColor.FromRGB(8, 6, 18);
        web.Opaque = false;
        web.BackgroundColor = bg;
        web.ScrollView.BackgroundColor = bg;
        // The page places itself with env(safe-area-inset-*) (viewport-fit=cover), as on Android.
        web.ScrollView.ContentInsetAdjustmentBehavior = UIScrollViewContentInsetAdjustmentBehavior.Never;
        var ucc = web.Configuration.UserContentController;
        ucc.AddUserScript(new WKUserScript(new NSString(IosShim), WKUserScriptInjectionTime.AtDocumentStart, true));
        ucc.AddScriptMessageHandler(new IosBridge(this), "ssnative");
        // Nothing but the bundled files may load in the view that owns the bridge.
        _ui.Navigating += (_, e) =>
        {
            if (!e.Url.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) e.Cancel = true;
        };
        // Resources/Raw is bundled at the app bundle's root, so the UI is at <bundle>/ui.
        var dir = Path.Combine(NSBundle.MainBundle.BundlePath, "ui");
        web.LoadFileUrl(NSUrl.FromFilename(Path.Combine(dir, "index.html")), NSUrl.FromFilename(dir));
        _ready = true;
    }

    private void ScriptIos(string js)
    {
        if (_ready && _ui.Handler?.PlatformView is WKWebView web) EvalQuiet(web, js);
    }

    private static async void EvalQuiet(WKWebView web, string js)
    {
        try { await web.EvaluateJavaScriptAsync(js); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"UI script: {ex.Message}"); }
    }

    /// <summary>Same shape as Android's EvaluateJavascript result: the value as JSON, so ParseState reads both.</summary>
    private static async Task<string?> EvaluateIosAsync(WKWebView web, string script, CancellationToken token)
    {
        try
        {
            var value = await web.EvaluateJavaScriptAsync(script).WaitAsync(token);
            return value switch
            {
                null => "null",
                NSString s => JsonSerializer.Serialize(s.ToString()),
                NSNumber n => n.ToString(),
                _ => value.ToString()
            };
        }
        catch (NSErrorException) { return "null"; }
    }

    private async Task<Func<string, CancellationToken, Task<string?>>> OpenTikTokMessagesAsync(WebView hidden, CancellationToken token)
    {
        while (hidden.Handler?.PlatformView is not WKWebView)
            await Task.Delay(100, token);
        var web = (WKWebView)hidden.Handler.PlatformView!;
        TikTokWebViewHelper.TryConfigureWebView(hidden, _session.GetLoginUserAgent() ?? AppConstants.DesktopChromeUserAgent);
        web.LoadRequest(new NSUrlRequest(new NSUrl(TikTokWebViewHelper.MessagesUrl + "?lang=en")));
        return (script, t) => EvaluateIosAsync(web, script, t);
    }

    /// <summary>Starts a run in the background, like Android's service: the UI hears "state" and a toast when it ends.</summary>
    /// <param name="forceAll">Also friends who already got a message today.</param>
    private bool StartIosRun(bool forceAll)
    {
        if (IosStreakRunner.IsRunning)
        {
            Emit("toast", T("שליחה כבר רצה כעת", "A run is already in progress"));
            return false;
        }
        _ = RunIosAsync(forceAll);
        return true;
    }

    private async Task RunIosAsync(bool forceAll)
    {
        try
        {
            await IosNotificationService.RequestPermissionAsync();
            var result = await IosStreakRunner.RunNowAsync(manual: forceAll);
            Emit("state");
            Emit("toast", IosRunText(result));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS run: {ex}");
            Emit("state");
            Emit("toast", T("השליחה נכשלה", "Sending failed"));
        }
    }

    private static string IosRunText(IosRunResult r) => r.Status switch
    {
        IosRunStatus.Completed when r.Sent > 0 => T($"נשלחו {r.Sent} מתוך {r.Total}", $"Sent {r.Sent} of {r.Total}"),
        IosRunStatus.Completed => T("השליחה הסתיימה", "The run finished"),
        IosRunStatus.NoFriendsDue => T("כל הנבחרים כבר קיבלו הודעה היום", "Everyone selected already got a message today"),
        IosRunStatus.NoCookies => T("צריך להתחבר שוב ל-TikTok", "Sign in to TikTok again"),
        IosRunStatus.Offline => T("אין חיבור לאינטרנט", "No internet connection"),
        IosRunStatus.TimedOut => T("השליחה לקחה יותר מדי זמן ונעצרה", "The run took too long and stopped"),
        IosRunStatus.AlreadyRunning => T("שליחה כבר רצה כעת", "A run is already in progress"),
        IosRunStatus.EngineMissing => T("מנוע השליחה חסר בגרסה הזו לאייפון", "The sending engine is missing from this iPhone build"),
        _ => T("השליחה נכשלה", "Sending failed")
    };

    /// <summary>
    /// iOS does not let an app send on its own at a set time. Turning on automatic sending opens the guide
    /// for the Shortcuts automation that runs the app's "Send streaks" action every day.
    /// </summary>
    private async Task SetUpIosAutoAsync()
    {
        await IosNotificationService.RequestPermissionAsync();
        await Navigation.PushAsync(new IosShortcutTutorialPage());
    }

    /// <summary>A daily local notification half an hour before the send time, while the reminder is on.</summary>
    private async Task SyncIosReminderAsync()
    {
        var center = UNUserNotificationCenter.Current;
        center.RemovePendingNotificationRequests([ReminderId]);
        if (!_settings.GetDailyReminderEnabled()) return;
        await IosNotificationService.RequestPermissionAsync();
        var at = new TimeSpan(_settings.GetFixedTimeHour(), _settings.GetFixedTimeMinute(), 0) - TimeSpan.FromMinutes(30);
        if (at < TimeSpan.Zero) at += TimeSpan.FromDays(1);
        var content = new UNMutableNotificationContent
        {
            Title = "Streak Saver",
            Body = T("בעוד חצי שעה נשלחות הודעות הרצף. כדאי לוודא שאתם מחוברים ל-TikTok.",
                     "Streak messages go out in half an hour. Make sure you are signed in to TikTok."),
            Sound = UNNotificationSound.Default
        };
        var when = new NSDateComponents { Hour = at.Hours, Minute = at.Minutes };
        var trigger = UNCalendarNotificationTrigger.CreateTrigger(when, true);
        center.AddNotificationRequest(UNNotificationRequest.FromIdentifier(ReminderId, content, trigger), null);
    }

    private sealed class IosBridge(MainWebPage page) : WKScriptMessageHandler
    {
        // weak: the web view's content controller keeps this handler alive
        private readonly WeakReference<MainWebPage> _page = new(page);

        public override void DidReceiveScriptMessage(WKUserContentController userContentController, WKScriptMessage message)
        {
            if (!_page.TryGetTarget(out var p) || message.Body is not NSDictionary body) return;
            var id = (body[new NSString("id")] as NSNumber)?.Int32Value ?? 0;
            var name = body[new NSString("name")]?.ToString() ?? "";
            var args = body[new NSString("args")]?.ToString() ?? "[]";
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                JsonNode? result = null;
                try { result = await p.HandleAsync(name, JsonNode.Parse(args)!.AsArray()); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Bridge {name}: {ex}"); }
                p.Script($"StreakBridge.done({id},{result?.ToJsonString() ?? "null"})");
            });
        }
    }
}
#endif
