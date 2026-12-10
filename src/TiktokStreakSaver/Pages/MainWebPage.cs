using System.Text.Json.Nodes;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

/// <summary>The app's main screen: the bundled HTML UI plus the native side of js/bridge.js.</summary>
public partial class MainWebPage : ContentPage
{
    private const string Root = "file:///android_asset/ui/";
    private readonly SettingsService _settings = new();
    private readonly SessionService _session = new();
    private readonly UpdateService _updates = new();
    private readonly WebView _ui = new();
    private readonly Grid _layout = new();
    private bool _ready, _checkedUpdate;
    private int _lastSkipped;

    /// <summary>The number is the app's own estimate; typing it counts as today, so a send today adds nothing.</summary>
    private async Task SetStreakAsync(string id)
    {
        var friend = _settings.GetFriendsList().FirstOrDefault(f => f.Id == id);
        if (friend is null) return;
        var text = await DisplayPromptAsync(T("עריכת הרצף", "Edit streak"),
            T("הערכה בלבד. האפליקציה תמשיך לספור מהמספר הזה (עד +1 ליום).", "An estimate only. The app counts on from this number (at most +1 a day)."),
            T("שמירה", "Save"), T("ביטול", "Cancel"), keyboard: Keyboard.Numeric, maxLength: 5,
            initialValue: friend.StreakOn(DateTime.Now)?.ToString() ?? "");
        if (int.TryParse(text, out var days) && days >= 0)
            _settings.MutateFriend(id, f => f.SetStreak(days, DateTime.Now));
    }

    /// <summary>Opens the friend's real TikTok conversation in an in-app view. Only on a tap.</summary>
    private Task OpenChatAsync(string id)
    {
        var friend = _settings.GetFriendsList().FirstOrDefault(f => f.Id == id);
        if (friend is null) return Task.CompletedTask;
        var name = !string.IsNullOrWhiteSpace(friend.DisplayName) ? friend.DisplayName : friend.Username;
        return Navigation.PushAsync(new ChatViewPage(name, _session.GetLoginUserAgent()));
    }

    public MainWebPage()
    {
        BackgroundColor = Color.FromArgb("#080612");
        _layout.Children.Add(_ui);
        Content = _layout;
#if ANDROID
        _ui.HandlerChanged += (_, _) =>
        {
            if (_ui.Handler?.PlatformView is not Android.Webkit.WebView web) return;
            web.Settings.JavaScriptEnabled = true;
            web.Settings.DomStorageEnabled = true;
            web.SetBackgroundColor(Android.Graphics.Color.ParseColor("#080612"));
            web.SetWebViewClient(new LocalOnlyClient());
            web.AddJavascriptInterface(new NativeBridge(this), "SSNative");
            web.LoadUrl(Root + "index.html");
            _ready = true;
        };
#elif IOS
        _ui.HandlerChanged += (_, _) => HookIos();
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            if (_session.IsSessionValid())
                await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_session);
            Emit("state");
            await AfterAppearingAsync();
            if (!_checkedUpdate)
            {
                _checkedUpdate = true;
                await CheckUpdateAsync(quiet: true);
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"MainWebPage: {ex}"); }
    }

    private void Script(string js)
    {
#if ANDROID
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_ready && _ui.Handler?.PlatformView is Android.Webkit.WebView web)
                web.EvaluateJavascript(js, null);
        });
#elif IOS
        MainThread.BeginInvokeOnMainThread(() => ScriptIos(js));
#endif
    }

    private static string Quote(string s) => JsonValue.Create(s)!.ToJsonString();

    private void Emit(string name, string? text = null) =>
        Script($"window.StreakBridge&&StreakBridge.emit({Quote(name)},{(text is null ? "null" : Quote(text))})");

    private static string T(string he, string en) => Loc.Hebrew ? he : en;
    private static JsonObject Both(string he, string en) => new() { ["he"] = he, ["en"] = en };
    private static JsonObject Same(string s) => Both(s, s);

    private static HashSet<string> Favorites =>
        Preferences.Default.Get("ui_favorites", "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    private async Task<JsonNode?> HandleAsync(string name, JsonArray args)
    {
        switch (name)
        {
            case "getState": return State();
            case "getFriends": return Friends();
            case "getHistory": return History();
            case "getAchievements": return Achievements();
            case "getSettings": return UiSettings();
            case "setSetting": await SetSettingAsync((string)args[0]!, args[1]); return true;
            case "setSelected":
                _settings.MutateFriend((string)args[0]!, f => f.IsEnabled = (bool)args[1]!);
                return true;
            case "setFavorite":
                var favorites = Favorites;
                if ((bool)args[1]!) favorites.Add((string)args[0]!); else favorites.Remove((string)args[0]!);
                Preferences.Default.Set("ui_favorites", string.Join(',', favorites));
                return true;
            case "sendToSelected":
                var started = await SendAsync();
                return new JsonObject { ["started"] = started, ["skipped"] = started ? _lastSkipped : 0 };
            case "setFriendTime":
                // "" clears the personal time so the friend follows the shared one again.
                var raw = (string?)args[1] ?? "";
                var valid = TimeSpan.TryParseExact(raw, @"hh\:mm", null, out _);
                _settings.MutateFriend((string)args[0]!, f => f.SendTime = valid ? raw : null);
                if (_settings.IsScheduled()) Schedule(true);
                return true;
            case "setStreak": await SetStreakAsync((string)args[0]!); return true;
            case "openChat": await OpenChatAsync((string)args[0]!); return true;
            case "getChat":
                // Message history is not read from TikTok yet: only the friend and an empty list.
                foreach (var n in Friends()) if ((string?)n!["id"] == (string)args[0]!) return new JsonObject { ["friend"] = n.DeepClone(), ["messages"] = new JsonArray() };
                return null;
            case "sendSticker": return await SendStickerAsync((string)args[0]!, (string?)args[1] ?? "");
            case "signIn": await SignInAsync(); return true;
            case "signOut": SignOut(); return true;
            case "checkUpdate": await CheckUpdateAsync(quiet: false); return true;
            case "refreshChats": await RefreshChatsAsync(); return true;
            default: return null;
        }
    }

    private JsonObject State()
    {
        var name = _session.GetDisplayName()?.Trim() ?? "";
        if (name == "User" || !_session.IsSessionValid()) name = ""; // placeholder default, not a real name
        var summary = AchievementService.GetSummary(_settings);
        return new JsonObject
        {
            ["signedIn"] = _session.IsSessionValid(),
            ["account"] = new JsonObject
            {
                ["handle"] = name.Length > 0 ? name : "TikTok",
                ["name"] = name.Length > 0 ? Same(name) : Both("החשבון שלך", "Your account"),
                ["initial"] = name.Length > 0 ? Same(System.Globalization.StringInfo.GetNextTextElement(name)) : Both("א", "Y")
            },
            ["streak"] = summary.CurrentStreak,
            ["appStreak"] = UsageStreak.Days,
            ["points"] = summary.TotalSent,
            ["sendTime"] = SendTime(),
            ["auto"] = _settings.IsScheduled()
        };
    }

    private string SendTime() => $"{_settings.GetFixedTimeHour():00}:{_settings.GetFixedTimeMinute():00}";

    private JsonArray Friends()
    {
        var favorites = Favorites;
        var list = new JsonArray();
        foreach (var f in _settings.GetFriendsList())
        {
            var label = !string.IsNullOrWhiteSpace(f.DisplayName) ? f.DisplayName : f.Username;
            if (string.IsNullOrWhiteSpace(label)) label = "?";
            var sentToday = f.LastMessageSent?.Date == DateTime.Today;
            list.Add((JsonNode)new JsonObject
            {
                ["id"] = f.Id,
                ["name"] = Same(label),
                ["streak"] = f.StreakOn(DateTime.Now) ?? 0,
                ["selected"] = f.IsEnabled,
                ["favorite"] = favorites.Contains(f.Id),
                ["paused"] = false,
                ["sendTime"] = f.SendTime,
                ["effectiveTime"] = f.EffectiveTime(_settings.GetSharedTime()).ToString(@"hh\:mm"),
                ["lastSent"] = f.LastMessageSent?.ToString("yyyy-MM-ddTHH:mm:ss"),
                ["message"] = f.ConsecutiveFailures > 0 ? Both("השליחה האחרונה נכשלה", "Last send failed")
                    : sentToday ? Both("נשלח היום", "Sent today") : Same(""),
                ["pendingToday"] = f.IsEnabled && !sentToday
            });
        }
        return list;
    }

    private JsonObject History()
    {
        var runs = new JsonArray();
        var days = new JsonObject();
        foreach (var run in _settings.GetRunHistory().OrderByDescending(r => r.RunTime))
        {
            var sent = run.FriendResults.Count(r => r.Success);
            var failed = run.FriendResults.Count - sent;
            if (sent + failed == 0)
            {
                if (!run.Failed) continue;
                failed = 1;
            }
            runs.Add((JsonNode)new JsonObject
            {
                ["at"] = run.RunTime.ToString("yyyy-MM-ddTHH:mm:ss"), ["sent"] = sent, ["failed"] = failed
            });
            var day = run.RunTime.ToString("yyyy-MM-dd");
            if (sent > 0) days[day] = "ok";
            else if (!days.ContainsKey(day)) days[day] = "miss";
        }
        return new JsonObject { ["runs"] = runs, ["days"] = days };
    }

    private JsonArray Achievements()
    {
        string[] tones = ["yellow", "orange", "redpink", "purple", "blue", "emerald", "gold", "rainbow"];
        var list = new JsonArray();
        var i = 0;
        foreach (var a in AchievementService.GetAchievements(_settings, AchievementService.GetSummary(_settings)))
            list.Add((JsonNode)new JsonObject
            {
                ["id"] = a.Id, ["tone"] = tones[i++ % tones.Length],
                ["title"] = Same(Loc.T(a.Title)), ["desc"] = Same(Loc.T(a.Description)),
                ["have"] = a.Current, ["need"] = a.Target
            });
        return list;
    }

    private JsonObject UiSettings() => new()
    {
        ["concept"] = Preferences.Default.Get("ui_concept", "glass"),
        ["mode"] = Preferences.Default.Get("ui_mode", "dark"),
        ["lang"] = Loc.Hebrew ? "he" : "en",
        ["reduceMotion"] = Preferences.Default.Get("ui_reduce_motion", false),
        ["sendTime"] = SendTime(),
        ["message"] = _settings.GetMessageText(),
        ["auto"] = _settings.IsScheduled(),
        ["remind"] = _settings.GetDailyReminderEnabled(),
        ["skipSent"] = Preferences.Default.Get("ui_skip_sent_today", true),
        ["version"] = AppInfo.Current.VersionString
    };

    private async Task SetSettingAsync(string key, JsonNode? value)
    {
        switch (key)
        {
            case "concept": Preferences.Default.Set("ui_concept", (string)value!); break;
            case "mode": Preferences.Default.Set("ui_mode", (string)value!); break;
            case "lang": Loc.Hebrew = (string)value! == "he"; break;
            case "reduceMotion": Preferences.Default.Set("ui_reduce_motion", (bool)value!); break;
            case "message":
                var text = ((string?)value)?.Trim();
                if (!string.IsNullOrEmpty(text)) _settings.SetMessageText(text);
                break;
            case "sendTime":
                if (!TimeSpan.TryParse((string?)value, out var time)) break;
                _settings.SetUseFixedTime(true);
                _settings.SetFixedTimeHour(time.Hours);
                _settings.SetFixedTimeMinute(time.Minutes);
                if (_settings.IsScheduled()) Schedule(true);
#if IOS
                await SyncIosReminderAsync();
#endif
                break;
            case "skipSent": Preferences.Default.Set("ui_skip_sent_today", (bool)value!); break;
            case "remind":
                _settings.SetDailyReminderEnabled((bool)value!);
#if ANDROID
                Platforms.Android.DailyReminderScheduler.Sync(Platform.CurrentActivity ?? Android.App.Application.Context);
                if ((bool)value!) await Permissions.RequestAsync<Permissions.PostNotifications>();
#elif IOS
                await SyncIosReminderAsync();
#endif
                break;
            case "auto":
                var on = (bool)value!;
                if (on) _settings.SetUseFixedTime(true);
                _settings.SetScheduled(on);
                Schedule(on);
#if IOS
                if (on) await SetUpIosAutoAsync();
#else
                if (on) await AskAlarmPermissionsAsync();
#endif
                break;
        }
    }

    private static void Schedule(bool on)
    {
#if ANDROID
        var context = Android.App.Application.Context;
        if (on) Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        else Platforms.Android.StreakScheduler.CancelSchedule(context);
#endif
    }

    private static async Task AskAlarmPermissionsAsync()
    {
#if ANDROID
        await Permissions.RequestAsync<Permissions.PostNotifications>();
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        if (!Platforms.Android.StreakScheduler.CanScheduleExactAlarms(context))
            Platforms.Android.StreakScheduler.RequestExactAlarmPermission(context);
        else if (!Platforms.Android.StreakScheduler.IsIgnoringBatteryOptimizations(context))
            Platforms.Android.StreakScheduler.RequestBatteryOptimizationExemption(context);
#else
        await Task.CompletedTask;
#endif
    }

    private async Task<bool> SendAsync()
    {
        if (!await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_session))
        {
            await SignInAsync();
            return false;
        }
        var enabled = _settings.GetEnabledFriends();
        var count = enabled.Count;
        _lastSkipped = 0;
        if (count == 0) { Emit("toast", T("קודם בוחרים חברים בצ׳אטים", "Choose friends in Chats first")); return false; }
        var already = enabled.Count(f => f.LastMessageSent?.Date == DateTime.Today);
        var skip = Preferences.Default.Get("ui_skip_sent_today", true);
        var resend = false;
        if (already > 0 && skip)
        {
            var fresh = count - already;
            var others = T($"שליחה ל-{fresh} שעוד לא קיבלו", $"Send to the {fresh} not yet messaged");
            var again = T($"שליחה שוב לכולם ({count})", $"Send again to everyone ({count})");
            var cancel = T("ביטול", "Cancel");
            var choice = await DisplayActionSheet(
                T($"{already} כבר קיבלו הודעה היום ויידלגו.", $"{already} already got a message today and will be skipped."),
                cancel, null, (fresh > 0 ? new[] { others, again } : new[] { again }));
            if (choice == again) resend = true;
            else if (choice == others) _lastSkipped = already;
            else return false;
        }
        else if (!await DisplayAlert(T("שליחה לכל הנבחרים", "Send to all selected"),
                already > 0
                    ? T($"ההודעה תישלח ל-{count} נבחרים, כולל {already} שכבר קיבלו היום. להמשיך?",
                        $"Your message goes to {count} selected, including {already} already messaged today. Continue?")
                    : T($"הודעת הרצף תישלח ל-{count} נבחרים. להמשיך?", $"Send your streak message to {count} selected?"),
                T("שליחה", "Send"), T("ביטול", "Cancel")))
            return false;
#if ANDROID
        Platforms.Android.Services.StreakService.ResendToday = resend || (already > 0 && !skip);
#endif
#if ANDROID
        if (await Permissions.RequestAsync<Permissions.PostNotifications>() != PermissionStatus.Granted)
        {
            Emit("toast", T("צריך לאשר התראות כדי לשלוח", "Allow notifications to send"));
            return false;
        }
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        if (!Platforms.Android.StreakScheduler.RunNow(context))
        {
            Platforms.Android.Services.StreakService.ResendToday = false;
            Emit("toast", T("שליחה כבר רצה או נחסמה", "A run is already in progress or was blocked"));
            return false;
        }
        WatchRun();
        return true;
#elif IOS
        return StartIosRun(forceAll: resend || (already > 0 && !skip));
#else
        return false;
#endif
    }

    private static readonly Dictionary<string, string> StickerText = new()
    {
        ["fire"] = "🔥", ["heart"] = "❤️", ["laugh"] = "😂", ["cool"] = "😎",
        ["party"] = "🥳", ["wave"] = "👋", ["moon"] = "🌙", ["muscle"] = "💪"
    };

    // Sends the sticker as its emoji through the same TikTok automation as the daily message, to this one friend.
    // Reports ok only when the run recorded a confirmed send, so the chat and the streak change only then.
    private async Task<JsonObject> SendStickerAsync(string friendId, string stickerId)
    {
        static JsonObject Fail(string e) => new() { ["ok"] = false, ["error"] = e };
#if ANDROID
        if (!StickerText.TryGetValue(stickerId, out var text)) return Fail("unknown-sticker");
        if (!await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_session)) { await SignInAsync(); return Fail("signed-out"); }
        if (await Permissions.RequestAsync<Permissions.PostNotifications>() != PermissionStatus.Granted)
        {
            Emit("toast", T("צריך לאשר התראות כדי לשלוח", "Allow notifications to send"));
            return Fail("permission");
        }
        var started = DateTime.Now;
        Platforms.Android.Services.StreakService.OneShotText = text;
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        if (!Platforms.Android.StreakScheduler.RunFailedTargets(context, new[] { friendId }))
        {
            Platforms.Android.Services.StreakService.OneShotText = null;
            Emit("toast", T("שליחה כבר רצה או נחסמה", "A run is already in progress or was blocked"));
            return Fail("busy");
        }
        await Task.Delay(1500);
        for (var i = 0; i < 240 && Platforms.Android.Services.StreakService.IsRunning; i++) await Task.Delay(1500);
        var friend = _settings.GetFriendsList().FirstOrDefault(f => f.Id == friendId);
        if (friend?.LastMessageSent is not { } at || at < started) return Fail("not-sent");
        Emit("state");
        return new JsonObject
        {
            ["ok"] = true,
            ["streak"] = friend.StreakOn(DateTime.Now) ?? 0,
            ["pendingToday"] = false,
            ["message"] = new JsonObject { ["id"] = "m" + at.Ticks, ["at"] = at.ToString("yyyy-MM-ddTHH:mm:ss") }
        };
#else
        // The iPhone engine sends only the daily message for now; the UI says so instead of a failure.
        await Task.CompletedTask;
        return Fail("not-supported");
#endif
    }

#if ANDROID
    private void WatchRun()
    {
        var timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(3);
        var ticks = 0;
        timer.Tick += (_, _) =>
        {
            if (++ticks > 1 && (!Platforms.Android.Services.StreakService.IsRunning || ticks > 600))
            {
                timer.Stop();
                Emit("state");
            }
        };
        timer.Start();
    }
#endif

    private void SignOut()
    {
#if ANDROID
        Android.Webkit.CookieManager.Instance?.RemoveAllCookies(null);
        Android.Webkit.CookieManager.Instance?.Flush();
#elif IOS
        TikTokWebViewHelper.ClearAllCookies();
#endif
        _session.ClearSession();
    }

    private async Task CheckUpdateAsync(bool quiet)
    {
        try
        {
            if (OperatingSystem.IsIOS())
            {
                // The update check offers an Android APK; an iPhone build is replaced by installing the new one.
                if (!quiet) Emit("toast", T("באייפון מעדכנים בהתקנה של הגרסה החדשה מהאתר", "On iPhone, update by installing the new build from the site"));
                return;
            }
            if (Navigation.ModalStack.Count > 0) return;
            var info = await _updates.CheckForUpdatesAsync();
            if (info is { HasUpdate: true })
                await Navigation.PushModalAsync(new AboutPopupPage(
                    "Update Available!", info.LatestVersion.TrimStart('v', 'V'), info.Changelog, true, info.ApkDownloadUrl));
            else if (!quiet)
                Emit("toast", info is null ? T("בדיקת העדכון נכשלה", "Update check failed")
                                           : T("הגרסה מעודכנת", "You are up to date"));
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Update check: {ex.Message}"); }
    }

#if ANDROID
    /// <summary>Nothing but the bundled files may load in the view that owns the bridge.</summary>
    private sealed class LocalOnlyClient : Android.Webkit.WebViewClient
    {
        public override bool ShouldOverrideUrlLoading(Android.Webkit.WebView? view, Android.Webkit.IWebResourceRequest? request) =>
            request?.Url?.ToString()?.StartsWith(Root, StringComparison.Ordinal) != true;
    }

    private sealed class NativeBridge(MainWebPage page) : Java.Lang.Object
    {
        [Android.Webkit.JavascriptInterface]
        [Java.Interop.Export("call")]
        public void Call(int id, string name, string args) => MainThread.BeginInvokeOnMainThread(async () =>
        {
            JsonNode? result = null;
            try { result = await page.HandleAsync(name, JsonNode.Parse(args)!.AsArray()); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Bridge {name}: {ex}"); }
            page.Script($"StreakBridge.done({id},{result?.ToJsonString() ?? "null"})");
        });
    }
#endif
}
