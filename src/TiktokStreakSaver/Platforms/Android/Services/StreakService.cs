using Android.App;
using Android.Content;
using Android.OS;
using Android.Webkit;
using Android.Runtime;
using AndroidX.Core.App;
using Android.Content.PM;
using Java.Interop;
using TiktokStreakSaver.Models;
using TiktokStreakSaver.Services;
using TiktokStreakSaver.Platforms.Android;
using WebView = Android.Webkit.WebView;

namespace TiktokStreakSaver.Platforms.Android.Services;

[Service(Name = AppConstants.PackageName + ".Services.StreakService", ForegroundServiceType = global::Android.Content.PM.ForegroundService.TypeDataSync)]
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class StreakService : Service
{
    private const string ChannelId = "streak_service_channel";
    private const string ChannelName = "Streak Service";
    /// <summary>Ongoing foreground + completion / offline alerts that should be visible (not Low importance).</summary>
    private const string StatusChannelId = "streak_status_channel";
    private const string StatusChannelName = "Streak status";
    private const int NotificationId = 1001;

    private WebView? _webView;
    private Handler? _mainHandler;
    private SettingsService? _settingsService;
    private List<FriendConfig>? _friendsToProcess;
    private int _currentFriendIndex;
    private StreakRunResult? _runResult;
    private HashSet<string>? _targetFriendIds;
    private PowerManager.WakeLock? _wakeLock;
    private string _baseScript = string.Empty;
    private readonly List<string> _disabledUsernames = new();
    private const string UserNotFoundError = "User not found in chat list";

    /// <summary>Set by a manual "send again" choice for the next run only; scheduled runs and retries always skip.</summary>
    internal static volatile bool ResendToday;

    /// <summary>Set by the alarm: this run only sends to friends whose personal or shared time has arrived.</summary>
    internal static volatile bool DueOnly;

    /// <summary>Set by the chat screen for one targeted run: this exact text (a sticker emoji) goes to the
    /// picked friend, selected or not, even if they were already messaged today.</summary>
    internal static volatile string? OneShotText;
    private string? _oneShotText;

    // ── Randomized Normal Messages state ──
    private List<string>? _shuffledNormalMessages;
    private int _normalMessageIndex = 0;

    private readonly Random _rng = new();

    // ── Service lifecycle flags ──
    private bool _isCancelRequested = false;
    private bool _automationStarted = false;

    // ── Run-level mutex: prevents concurrent automation sessions ──
    private static volatile bool _isRunning = false;
    private static readonly object _runLock = new();

    /// <summary>
    /// True while an automation session is active. Checked by StreakScheduler.RunNow
    /// and OnStartCommand to prevent overlapping runs.
    /// </summary>
    public static bool IsRunning => _isRunning;

    private int _cooldownSkippedCount = 0;

    private int _failureAttemptsForCurrentFriend;
    private const int MaxSendAttemptsPerFriend = 4;

    // ── Watchdogs and completion guard ──
    private static readonly TimeSpan TargetTimeout = TimeSpan.FromMinutes(8);
    private static readonly TimeSpan PageTimeout = TimeSpan.FromMinutes(2);
    private const int MaxRunMinutes = 60;
    private Java.Lang.Runnable? _stepTimeout;
    private Java.Lang.Runnable? _runTimeout;
    private Java.Lang.Runnable? _startAfterLoad;
    private bool _startPending;
    private bool _completed;
    private int _runId;
    /// <summary>Random nonce of the attempt in flight, or null when none is.</summary>
    private string? _pendingToken;
    private volatile string? _sendStartedFriendId;

    private static readonly object LogLock = new();
    private static readonly List<string> _logs = new();

    public static List<string> GetLogs()
    {
        lock (LogLock)
            return new List<string>(_logs);
    }

    public static void ClearLogs()
    {
        lock (LogLock)
            _logs.Clear();
    }

    private static void AppLog(string phase, string username, string message)
    {
        var entry = $"[{DateTime.Now:HH:mm:ss}] [{phase}] [{username}] {message}";
        lock (LogLock)
            _logs.Add(entry);
        System.Diagnostics.Debug.WriteLine(entry);
    }

    public override void OnCreate()
    {
        base.OnCreate();

        // Create notification channel FIRST before anything else
        CreateNotificationChannel();
        CreateStatusNotificationChannel();

        _mainHandler = new Handler(Looper.MainLooper!);
        _settingsService = new SettingsService();
        _stepTimeout = new Java.Lang.Runnable(OnStepTimeout);
        _startAfterLoad = new Java.Lang.Runnable(() =>
        {
            _startPending = false;
            ProcessNextFriend();
        });
        _runTimeout = new Java.Lang.Runnable(() => CompleteService(false, "Run timed out"));
        AcquireWakeLock();

        // Start foreground IMMEDIATELY in OnCreate to avoid ANR
        StartForegroundServiceImmediate();
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (intent?.Action == "STOP_SERVICE")
        {
            _isCancelRequested = true;
            AppLog("SYSTEM", "-", "Service stop requested by user");
            if (_isRunning)
            {
                CompleteService(false, "Run stopped by user.", userStopped: true);
            }
            else
            {
                StopForeground(StopForegroundFlags.Remove);
                StopSelf();
            }
            return StartCommandResult.NotSticky;
        }

        // Ensure we're in foreground mode (in case OnCreate didn't complete it)
        StartForegroundServiceImmediate();

        // ── Run-level mutex: ignore duplicate starts while a session is active ──
        // IMPORTANT: Do not StopSelf() here — a second start (e.g. alarm + Run now) would kill the in-flight run.
        lock (_runLock)
        {
            if (_isRunning)
            {
                AppLog("SYSTEM", "-", "OnStartCommand ignored — automation already running");
                return StartCommandResult.NotSticky;
            }
            _isRunning = true;
        }

        var targetIds = intent?.GetStringExtra(StreakScheduler.ExtraTargetFriendIds);
        _targetFriendIds = string.IsNullOrWhiteSpace(targetIds)
            ? null
            : targetIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.Ordinal);
        _isCancelRequested = false;
        _completed = false;
        _runId++;
        _runResult = null;
        _pendingToken = null;
        _startPending = false;
        _sendStartedFriendId = null;
        _failureAttemptsForCurrentFriend = 0;
        _disabledUsernames.Clear();
        AcquireWakeLock();
        _mainHandler?.PostDelayed(_runTimeout!, (long)TimeSpan.FromMinutes(MaxRunMinutes).TotalMilliseconds);

        // Start the WebView automation on main thread
        _mainHandler?.Post(StartWebViewAutomation);

        // Sticky: if Android kills the service mid-run, the system will recreate
        // the service so the run can resume.
        return StartCommandResult.Sticky;
    }

    private void StartForegroundServiceImmediate()
    {
        try
        {
            var notification = CreateNotification("Preparing to send streaks...");

            if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
            {
                // Android 10+ requires specifying the foreground service type
                StartForeground(NotificationId, notification, ForegroundService.TypeDataSync);
            }
            else
            {
                StartForeground(NotificationId, notification);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"StartForeground error: {ex.Message}");
        }
    }

    public override IBinder? OnBind(Intent? intent) => null;

    public override void OnDestroy()
    {
        // Safety net: release the run-level mutex if the service is destroyed
        // without CompleteService being called (e.g. system kill while WebView is loading).
        lock (_runLock)
        {
            _isRunning = false;
        }
        _completed = true;
        _mainHandler?.RemoveCallbacksAndMessages(null);
        ReleaseWakeLock();
        CleanupWebView();
        base.OnDestroy();
    }

    private void AcquireWakeLock()
    {
        ReleaseWakeLock();
        var powerManager = (PowerManager?)GetSystemService(PowerService);
        _wakeLock = powerManager?.NewWakeLock(WakeLockFlags.Partial, "TiktokStreakSaver::StreakWakeLock");
        // Slightly longer than the run watchdog.
        _wakeLock?.Acquire((MaxRunMinutes + 5) * 60L * 1000);
    }

    private void ReleaseWakeLock()
    {
        if (_wakeLock?.IsHeld == true)
        {
            _wakeLock.Release();
        }
    }

    private void CreateNotificationChannel()
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
            var notificationManager = (NotificationManager?)GetSystemService(NotificationService);
            if (notificationManager == null) return;

            // Check if channel already exists
            var existingChannel = notificationManager.GetNotificationChannel(ChannelId);
            if (existingChannel != null) return;

            var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Low)
            {
                Description = "Notification channel for streak service"
            };
            channel.SetShowBadge(false);

            notificationManager?.CreateNotificationChannel(channel);
        }
    }

    private void CreateStatusNotificationChannel()
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
            var notificationManager = (NotificationManager?)GetSystemService(NotificationService);
            if (notificationManager == null) return;

            if (notificationManager.GetNotificationChannel(StatusChannelId) != null) return;

            var channel = new NotificationChannel(StatusChannelId, StatusChannelName, NotificationImportance.Default)
            {
                Description = "Run results and connection issues"
            };
            notificationManager.CreateNotificationChannel(channel);
        }
    }

    private Notification CreateNotification(string message)
    {
        var intent = new Intent(this, typeof(MainActivity));
        intent.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        var pendingIntent = PendingIntent.GetActivity(this, 0, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var builder = new NotificationCompat.Builder(this, ChannelId)
            .SetContentTitle("TikTok Streak Saver")
            .SetContentText(message)
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(message))
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetContentIntent(pendingIntent)
            .SetOngoing(true)
            .SetForegroundServiceBehavior(NotificationCompat.ForegroundServiceImmediate)
            .SetCategory(NotificationCompat.CategoryService)
            .SetPriority(NotificationCompat.PriorityLow)
            .SetProgress(0, 0, true);

        return builder.Build()!;
    }

    private void UpdateNotification(string message, int progress = -1, int max = 0)
    {
        var intent = new Intent(this, typeof(MainActivity));
        intent.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        var pendingIntent = PendingIntent.GetActivity(this, 0, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var builder = new NotificationCompat.Builder(this, ChannelId)
            .SetContentTitle("TikTok Streak Saver")
            .SetContentText(message)
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(message))
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetContentIntent(pendingIntent)
            .SetOngoing(true)
            .SetForegroundServiceBehavior(NotificationCompat.ForegroundServiceImmediate)
            .SetCategory(NotificationCompat.CategoryService)
            .SetPriority(NotificationCompat.PriorityLow);

        if (progress >= 0 && max > 0)
            builder!.SetProgress(max, progress, false);
        else
            builder!.SetProgress(0, 0, true);

        var notificationManager = (NotificationManager?)GetSystemService(NotificationService);
        notificationManager?.Notify(NotificationId, builder.Build()!);
    }

    private async void StartWebViewAutomation()
    {
        var runId = _runId;
        try
        {
            _automationStarted = false;

            _currentFriendIndex = 0;
            var isTargetedRetry = _targetFriendIds is { Count: > 0 };
            _runResult = new StreakRunResult { IsTargetedRetry = isTargetedRetry };
            _cooldownSkippedCount = 0;
            ClearLogs();

            _friendsToProcess = new List<FriendConfig>();

            _oneShotText = isTargetedRetry ? OneShotText : null;
            OneShotText = null;
            var allEnabled = (_oneShotText != null ? _settingsService?.GetFriendsList() : _settingsService?.GetEnabledFriends())
                ?? new List<FriendConfig>();
            if (isTargetedRetry)
            {
                allEnabled = allEnabled
                    .Where(friend => _targetFriendIds!.Contains(friend.Id))
                    .ToList();
                AppLog("SYSTEM", "-", $"Targeted retry requested for {_targetFriendIds!.Count} IDs; {allEnabled.Count} enabled targets matched");
            }
            var today = DateTime.Now.Date;
            var resend = ResendToday && !isTargetedRetry;
            ResendToday = false;
            var dueOnly = DueOnly && !isTargetedRetry;
            DueOnly = false;
            var sharedTime = _settingsService?.GetSharedTime() ?? new TimeSpan(23, 0, 0);

            foreach (var friend in allEnabled)
            {
                if (dueOnly && DateTime.Now.TimeOfDay < friend.EffectiveTime(sharedTime) - TimeSpan.FromMinutes(1))
                    continue; // their time has not come yet; a later alarm covers them
                // Applies to targeted retries too: an unconfirmed send is listed as failed.
                if (_oneShotText == null && !resend && friend.LastMessageSent.HasValue &&
                    friend.LastMessageSent.Value.Date == today)
                {
                    _cooldownSkippedCount++;
                    AppLog("SKIP", $"@{friend.Username}",
                        $"Already messaged today at {friend.LastMessageSent.Value:HH:mm}");
                }
                else
                {
                    _friendsToProcess.Add(friend);
                }
            }

            ApplyChatPriority(_friendsToProcess);

            // Initialize randomized message pool if user opted in.
            if (_settingsService?.GetRandomizeNormalMessages() == true)
            {
                _shuffledNormalMessages = new List<string>(SettingsService.BuiltInStreakMessages);
                ShuffleList(_shuffledNormalMessages);
                _normalMessageIndex = 0;
                AppLog("SYSTEM", "-", $"Randomized messages enabled: {_shuffledNormalMessages.Count} variants loaded");
            }
            else
            {
                _shuffledNormalMessages = null;
            }

            AppLog("SYSTEM", "-",
                $"Starting automation: {_friendsToProcess.Count} to process, {_cooldownSkippedCount} skipped (already sent today)");

            if (_friendsToProcess.Count == 0)
            {
                var msg = _cooldownSkippedCount > 0
                    ? $"All {_cooldownSkippedCount} friends already messaged today"
                    : isTargetedRetry
                        ? "No matching enabled retry targets"
                    : "No friends configured";
                CompleteService(_cooldownSkippedCount > 0, msg);
                return;
            }

            if (!NetworkConnectivity.HasWifiOrCellularInternet(this))
            {
                CompleteSkippedNoNetwork();
                return;
            }

            UpdateNotification("Preparing automation...");

            using var resourceStream = await FileSystem.OpenAppPackageFileAsync("tiktok_automation.js");
            using var reader = new StreamReader(resourceStream);
            this._baseScript = await reader.ReadToEndAsync();
            this._baseScript = string.Join("\n", this._baseScript.Split('\n').Where(line => !line.TrimStart().StartsWith("//")));
            this._baseScript = System.Text.RegularExpressions.Regex.Replace(this._baseScript, @"\s+", " ").Trim();

            // Stopped or timed out while the script was loading.
            if (_completed || runId != _runId) return;

            // Reuse the UA captured at login time so cookies stay valid; fall back to a modern Chrome desktop UA.
            var sessionService = new SessionService();
            var loginUa = sessionService.GetLoginUserAgent()
                ?? "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

            // WebView must be created on a thread with a Looper. Some OEM builds
            // (HyperOS) crash or refuse navigation when it is constructed off the UI thread.
            _mainHandler!.Post(() =>
            {
                try
                {
                    _webView = new WebView(this);
                    _webView.ResumeTimers();
                    _webView.Settings.JavaScriptEnabled = true;
                    _webView.Settings.DomStorageEnabled = true;
                    _webView.Settings.DatabaseEnabled = true;
                    _webView.Settings.CacheMode = CacheModes.Normal;
                    _webView.Settings.UserAgentString = loginUa;

                    _webView.Settings.SetSupportZoom(false);
                    _webView.Settings.BuiltInZoomControls = false;
                    _webView.Settings.UseWideViewPort = false;
                    _webView.Settings.LoadWithOverviewMode = false;
                    _webView.SetInitialScale(100);

                    // Layout() takes physical pixels. Scale the 1920×1080 CSS viewport by
                    // density so TikTok's virtualized inbox still has a full desktop size.
                    var dm = Resources?.DisplayMetrics;
                    float density = dm?.Density ?? 2.0f;
                    int widthPx = (int)(1920 * density);
                    int heightPx = (int)(1080 * density);
                    _webView.Layout(0, 0, widthPx, heightPx);

                    var cookieManager = CookieManager.Instance;
                    cookieManager?.SetAcceptCookie(true);
                    cookieManager?.SetAcceptThirdPartyCookies(_webView, true);
                    cookieManager?.Flush();

                    _webView.SetWebViewClient(new StreakWebViewClient(this));
                    _webView.AddJavascriptInterface(new StreakJsInterface(this), "StreakApp");
                    _webView.LoadUrl("https://www.tiktok.com/messages?lang=en");
                    ArmStepTimeout(PageTimeout);

                    _mainHandler.PostDelayed(() =>
                    {
                        if (!IsMessagesUrl(_webView?.Url))
                        {
                            _webView?.LoadUrl("https://www.tiktok.com/messages?lang=en");
                            _mainHandler.PostDelayed(() =>
                            {
                                if (!IsMessagesUrl(_webView?.Url))
                                {
                                    CompleteService(false, "Could not navigate to tiktok.com/messages");
                                }
                            }, 5000);
                        }
                    }, 5000);
                }
                catch (Exception ex)
                {
                    CompleteService(false, $"Error initializing WebView on MainThread: {ex.Message}");
                }
            });
        }
        catch (Exception ex)
        {
            CompleteService(false, $"Error starting WebView: {ex.Message}");
        }
    }

    private void CleanupWebView()
    {
        var webView = _webView;
        _webView = null;
        if (webView == null) return;

        _mainHandler?.Post(() =>
        {
            webView.StopLoading();
            webView.Destroy();
        });
    }

    // Some accounts are redirected to Business Suite, which frames the messages page.
    private static bool IsMessagesUrl(string? url)
    {
        if (!TikTokWebViewHelper.IsTikTokHttpsUrl(url)) return false;

        var path = new Uri(url!).AbsolutePath.TrimEnd('/') + "/";
        return path.StartsWith("/messages/", StringComparison.Ordinal) ||
               path.StartsWith("/business-suite/messages/", StringComparison.Ordinal);
    }

    internal void OnPageLoaded(string url)
    {
        // Check if we're on the messages page
        if (IsMessagesUrl(url))
        {
            // Guard: only start the automation chain once (first page load).
            // Subsequent friends reuse the same SPA session — inject script only (no full reload).
            // A redirect that finishes before the first injection restarts the delay,
            // so the script is not injected into a page that is being replaced.
            if (_automationStarted && !_startPending) return;
            _automationStarted = true;
            _startPending = true;
            _mainHandler?.RemoveCallbacks(_stepTimeout!);

            UpdateNotification("Connecting to TikTok...");
            AppLog("NAVIGATION", "-", "Messages page ready");
            // Wait a bit for the page to fully render, then start automation
            _mainHandler?.RemoveCallbacks(_startAfterLoad!);
            _mainHandler?.PostDelayed(_startAfterLoad!, 5000);
        }
        else if (url.Contains("login"))
        {
            AppLog("NAVIGATION", "-", "TikTok login required");
            // User needs to login
            CompleteService(false, "TikTok login required. Please login via the app first.");
        }
    }

    private void ProcessNextFriend()
    {
        if (_isCancelRequested || _completed) return;

        // When "Skip Unreachable Users" is OFF, abort the entire run on any per-user failure
        bool skipUnreachable = _settingsService?.GetSkipUnreachableUsers() ?? false;
        if (!skipUnreachable && _runResult is not null && _runResult.Failed)
        {
            CompleteService(false, $"Run stopped: {_runResult.ErrorMessage ?? _runResult.FriendsErrorMessage}");
            return;
        }

        if (_friendsToProcess == null || _currentFriendIndex >= _friendsToProcess.Count)
        {
            // All friends processed — mark success only if every friend succeeded
            var allSucceeded = _runResult?.FriendResults.All(r => r.Success) ?? false;
            var completionMessage = allSucceeded
                ? "All messages sent successfully"
                : $"{_runResult?.FriendResults.Count(r => r.Success) ?? 0} of {_runResult?.FriendResults.Count ?? 0} sent";
            CompleteService(allSucceeded, completionMessage);
            return;
        }

        var friend = _friendsToProcess[_currentFriendIndex];

        var logTarget = friend.IsGroup ? $"Group: {friend.DisplayName}" : $"@{friend.Username}";
        AppLog("PROCESS", logTarget, "Starting regular messaging");

        SendCurrentFriendMessage();
    }

    private void SendCurrentFriendMessage()
    {
        if (_isCancelRequested || _completed) return;
        if (_friendsToProcess == null || _currentFriendIndex >= _friendsToProcess.Count) return;

        var friend = _friendsToProcess[_currentFriendIndex];
        string message;

        if (_oneShotText != null)
        {
            message = _oneShotText;
        }
        else if (_shuffledNormalMessages != null && _shuffledNormalMessages.Count > 0)
        {
            message = _shuffledNormalMessages[_normalMessageIndex % _shuffledNormalMessages.Count];
            _normalMessageIndex++;
            // Reshuffle when pool is exhausted so the same per-run sequence is not repeated.
            if (_normalMessageIndex >= _shuffledNormalMessages.Count)
            {
                ShuffleList(_shuffledNormalMessages);
                _normalMessageIndex = 0;
            }
        }
        else
        {
            message = _settingsService?.GetMessageText() ?? SettingsService.DefaultMessage;
        }

        var displayLabel = friend.IsGroup ? friend.DisplayName : $"@{friend.Username}";
        UpdateNotification($"{_currentFriendIndex + 1}/{_friendsToProcess.Count} \u2014 Processing: {displayLabel}",
            _currentFriendIndex, _friendsToProcess.Count);

        // For groups TikTok has no @handle, so we match the chat header by display name instead.
        var target = friend.IsGroup ? friend.DisplayName : friend.Username;
        if (string.IsNullOrWhiteSpace(target))
        {
            var error = friend.IsGroup ? "Group name is empty" : "Username is empty";
            RecordFailure(friend, error);
            _mainHandler?.PostDelayed(ProcessNextFriend, 1000);
            return;
        }

        // The message and target are only ever injected into the TikTok messages page.
        if (!IsMessagesUrl(_webView?.Url))
        {
            CompleteService(false, "TikTok left the messages page");
            return;
        }

        _pendingToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
        var js = WrapAttemptScript(GetFriendMessageScript(target, message, friend.IsGroup, friend.MatchByName), _pendingToken, friend.Id);
        ArmStepTimeout(TargetTimeout);
        _webView?.EvaluateJavascript(js, null);
    }

    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void ApplyChatPriority(List<FriendConfig> friends)
    {
        var priority = _settingsService?.GetChatPriority() ?? SettingsService.ChatPriorityMixed;
        if (priority == SettingsService.ChatPriorityMixed)
            return;

        bool groupsFirst = priority == SettingsService.ChatPriorityGroupsFirst;
        var ordered = friends
            .Select((friend, index) => new { friend, index })
            .OrderBy(item => item.friend.IsGroup == groupsFirst ? 0 : 1)
            .ThenBy(item => item.index)
            .Select(item => item.friend)
            .ToList();
        friends.Clear();
        friends.AddRange(ordered);
        AppLog("SYSTEM", "-", $"Chat priority applied: {priority}");
    }

    /// <summary>
    /// Shadows StreakApp for one injection so every callback carries its attempt token,
    /// and so the "[SEND]" log line (emitted right before sending) is seen by the service.
    /// </summary>
    private static string WrapAttemptScript(string script, string token, string friendId)
    {
        var id = System.Text.Json.JsonSerializer.Serialize(friendId, AppJsonContext.Default.String);
        return "(function (native) { var StreakApp = {" +
               "log: function (m) { if (String(m).indexOf('[SEND]') === 0) { native.sending(" + id + "); } native.log(m); }," +
               $"onMessageSent: function (u, s, e) {{ native.onAttemptResult('{token}', s, e); }}" +
               "};\n" + script + "\n})(window.StreakApp);";
    }

    private string GetFriendMessageScript(string target, string message, bool isGroup, bool byName)
    {
        // User text is injected as complete JSON string literals, which replace the quoted
        // placeholders. A single pass means inserted text is never re-scanned for placeholders.
        var targetLiteral = System.Text.Json.JsonSerializer.Serialize(target ?? string.Empty, AppJsonContext.Default.String);
        var messageLiteral = System.Text.Json.JsonSerializer.Serialize(message ?? string.Empty, AppJsonContext.Default.String);

        return System.Text.RegularExpressions.Regex.Replace(
            this._baseScript,
            @"'\[UserName\]'|'\[Message\]'|\[IsGroup\]|\[ByName\]",
            match => match.Value switch
            {
                "'[UserName]'" => targetLiteral,
                "'[Message]'" => messageLiteral,
                "[ByName]" => byName ? "true" : "false",
                _ => isGroup ? "true" : "false"
            });
    }

    internal void OnMessageResult(string token, bool success, string error)
    {
        // Only the attempt currently in flight may report, and only once.
        if (_completed || _isCancelRequested || token != _pendingToken) return;
        if (_friendsToProcess == null || _currentFriendIndex >= _friendsToProcess.Count) return;

        _pendingToken = null;
        _mainHandler?.RemoveCallbacks(_stepTimeout!);

        var friend = _friendsToProcess[_currentFriendIndex];
        var username = friend.IsGroup ? friend.DisplayName : friend.Username;
        var label = friend.IsGroup ? $"Group: {friend.DisplayName}" : $"@{username}";

        if (!success)
        {
            _failureAttemptsForCurrentFriend++;
            // Never retry once the send was triggered: the message may already be out.
            if (_sendStartedFriendId != friend.Id && _failureAttemptsForCurrentFriend < MaxSendAttemptsPerFriend)
            {
                AppLog("RETRY", label,
                    $"Attempt {_failureAttemptsForCurrentFriend}/{MaxSendAttemptsPerFriend}: {error}");
                _mainHandler?.PostDelayed(SendCurrentFriendMessage, 3000);
                return;
            }

            RecordFailure(friend, error);
            UpdateNotification($"{_currentFriendIndex}/{_friendsToProcess.Count} : Failed: {label}", _currentFriendIndex, _friendsToProcess.Count);
            _mainHandler?.PostDelayed(ProcessNextFriend, 3000);
            return;
        }

        _settingsService?.MutateFriend(friend.Id, f =>
        {
            f.SuccessCount++;
            f.CountStreakDay(DateTime.Now);
            f.ConsecutiveFailures = 0;
            f.LastMessageSent = DateTime.Now;
        });
        AppLog("SUCCESS", label, "Message sent");

        _runResult?.FriendResults.Add(new FriendMessageResult
        {
            FriendId = friend.Id,
            Username = username,
            Success = true,
            ErrorMessage = null
        });

        AdvanceToNextFriend(username);
    }

    /// <summary>Records a terminal failure for the current target and moves past it.</summary>
    private void RecordFailure(FriendConfig friend, string error)
    {
        var username = friend.IsGroup ? friend.DisplayName : friend.Username;
        var label = friend.IsGroup ? $"Group: {friend.DisplayName}" : $"@{username}";
        bool skipUnreachable = _settingsService?.GetSkipUnreachableUsers() ?? false;
        bool disabled = false;

        // Apply to the stored record so edits made during the run are kept.
        _settingsService?.MutateFriend(friend.Id, f =>
        {
            f.FailureCount++;
            f.ConsecutiveFailures++;
            if (skipUnreachable && error == UserNotFoundError && f.FailureCount >= 3)
            {
                f.IsEnabled = false;
                disabled = true;
            }
        });

        AppLog("FAIL", label, error);
        if (disabled)
        {
            _disabledUsernames.Add(label);
            AppLog("DISABLED", label, "Auto-disabled — not found in chat list after 3 failed runs");
        }

        _runResult?.FriendResults.Add(new FriendMessageResult
        {
            FriendId = friend.Id,
            Username = username,
            Success = false,
            ErrorMessage = error
        });

        _failureAttemptsForCurrentFriend = 0;
        _currentFriendIndex++;
    }

    /// <summary>
    /// Called by the page just before it triggers the send. Marking the target now means a
    /// timeout, Stop, crash or process kill after this point cannot cause a second message today.
    /// </summary>
    internal void OnSendStarting(string friendId)
    {
        _sendStartedFriendId = friendId;
        _settingsService?.MutateFriend(friendId, f => f.LastMessageSent = DateTime.Now);
    }

    private void ArmStepTimeout(TimeSpan timeout)
    {
        _mainHandler?.RemoveCallbacks(_stepTimeout!);
        _mainHandler?.PostDelayed(_stepTimeout!, (long)timeout.TotalMilliseconds);
    }

    private void OnStepTimeout()
    {
        if (_completed) return;

        if (_pendingToken == null || _friendsToProcess == null || _currentFriendIndex >= _friendsToProcess.Count)
        {
            CompleteService(false, "TikTok page did not load in time");
            return;
        }

        _pendingToken = null;
        var friend = _friendsToProcess[_currentFriendIndex];
        RecordFailure(friend, _sendStartedFriendId == friend.Id
            ? "Timed out after sending; delivery unconfirmed"
            : "Timed out");

        if (_currentFriendIndex >= _friendsToProcess.Count)
        {
            ProcessNextFriend();
            return;
        }

        // Reload so the hung script cannot keep clicking while the next one runs.
        _automationStarted = false;
        ArmStepTimeout(PageTimeout);
        _webView?.LoadUrl("https://www.tiktok.com/messages?lang=en");
    }

    internal void OnRendererGone() => CompleteService(false, "The TikTok page crashed");

    public override void OnTimeout(int startId, ForegroundService fgsType)
    {
        CompleteService(false, "Android stopped the background run (time limit)");
        StopSelf();
    }

    private void AdvanceToNextFriend(string username)
    {
        var prevFriend = _friendsToProcess != null && _currentFriendIndex < _friendsToProcess.Count
            ? _friendsToProcess[_currentFriendIndex] : null;
        var sentLabel = prevFriend?.IsGroup == true ? prevFriend.DisplayName : $"@{username}";

        _currentFriendIndex++;
        _failureAttemptsForCurrentFriend = 0;
        var completedCount = _currentFriendIndex;
        var totalCount = _friendsToProcess?.Count ?? 0;
        var resultText = $"{completedCount}/{totalCount} : Sent to {sentLabel}";
        UpdateNotification(resultText, completedCount, totalCount);

        if (_currentFriendIndex < totalCount)
        {
            AppLog("NAVIGATION", "-", "Next friend — injecting without reloading /messages");
            _mainHandler?.PostDelayed(ProcessNextFriend, 3000);
        }
        else
            _mainHandler?.PostDelayed(ProcessNextFriend, 1000);
    }

    private PendingIntent CreateMainActivityPendingIntent()
    {
        var intent = new Intent(this, typeof(MainActivity));
        intent.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        return PendingIntent.GetActivity(this, 1, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;
    }

    private void CompleteSkippedNoNetwork()
    {
        if (_completed) return;
        _completed = true;
        _mainHandler?.RemoveCallbacksAndMessages(null);

        try
        {
            if (_runResult != null && _settingsService != null)
            {
                _runResult.Success = false;
                _runResult.ErrorMessage = "Skipped: no Wi‑Fi or mobile data";
                _settingsService.AddRunResult(_runResult);
            }

            var attempt = StreakScheduler.TryScheduleRetryOrGiveUp(this, SettingsService.FailureReasonNoNetwork);
            var max = SettingsService.MaxRetriesPerDay;

            string title;
            string body;
            if (attempt > 0)
            {
                title = "TikTok Streak Saver — offline";
                body = $"No Wi‑Fi or mobile data. Streak run skipped; retrying in 1 hour (attempt {attempt}/{max}).";
                UpdateNotification($"No Wi‑Fi or mobile data — retry in 1 hour ({attempt}/{max})");
            }
            else
            {
                title = "TikTok Streak Saver — gave up for today";
                body = $"No Wi‑Fi or mobile data after {max} retries. Will try again on the next scheduled run.";
                UpdateNotification($"No Wi‑Fi or mobile data — {max} retries exhausted");
            }

            var finalNotification = new NotificationCompat.Builder(this, StatusChannelId)
                .SetContentTitle(title)
                .SetContentText(body)
                .SetStyle(new NotificationCompat.BigTextStyle().BigText(body))
                .SetSmallIcon(Resource.Drawable.ic_notification)
                .SetContentIntent(CreateMainActivityPendingIntent())
                .SetAutoCancel(true)
                .SetPriority(NotificationCompat.PriorityDefault)
                .Build()!;

            var notificationManager = (NotificationManager?)GetSystemService(NotificationService);
            notificationManager?.Notify(NotificationId + 1, finalNotification);
        }
        finally
        {
            lock (_runLock)
            {
                _isRunning = false;
            }

            CleanupWebView();
            StopForeground(StopForegroundFlags.Remove);
            StopSelf();
        }
    }

    private void CompleteService(bool success, string message, bool userStopped = false)
    {
        if (_completed) return;
        _completed = true;
        _pendingToken = null;
        _mainHandler?.RemoveCallbacksAndMessages(null);

        try
        {
            // Update run result
            if (_runResult != null && _settingsService != null)
            {
                _runResult.Success = success;
                _runResult.ErrorMessage = success ? null : message;
                _settingsService.AddRunResult(_runResult);
                _settingsService.SetLastRunTime(DateTime.Now);
            }
            else if (userStopped)
            {
                _settingsService?.SetLastRunTime(DateTime.Now);
            }

            // Show completion notification
            var results = _runResult?.FriendResults ?? new List<FriendMessageResult>();
            var successCount = results.Count(r => r.Success);
            var failedResults = results.Where(r => !r.Success).ToList();
            var totalAttempted = results.Count;

            var summaryParts = new List<string>();
            if (totalAttempted > 0)
                summaryParts.Add($"{successCount}/{totalAttempted} sent");

            if (failedResults.Count > 0)
            {
                var failedNames = failedResults
                    .Select(GetResultDisplayLabel)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var visibleNames = string.Join(", ", failedNames.Take(5));
                var remaining = Math.Max(0, failedNames.Count - 5);
                var namesText = string.IsNullOrEmpty(visibleNames)
                    ? string.Empty
                    : $" ({visibleNames}{(remaining > 0 ? $", +{remaining} more" : string.Empty)})";
                summaryParts.Add($"{failedResults.Count} failed{namesText}");
            }

            if (_disabledUsernames.Count > 0)
                summaryParts.Add($"{_disabledUsernames.Count} disabled");
            if (_cooldownSkippedCount > 0)
                summaryParts.Add($"{_cooldownSkippedCount} already sent today");

            string finalText = summaryParts.Count > 0
                ? $"Done: {string.Join(", ", summaryParts)}"
                : $"Stopped: {message}";

            var finalNotification = new NotificationCompat.Builder(this, StatusChannelId)
                .SetContentTitle("TikTok Streak Saver")
                .SetContentText(finalText)
                .SetStyle(new NotificationCompat.BigTextStyle().BigText(finalText))
                .SetSmallIcon(Resource.Drawable.ic_notification)
                .SetContentIntent(CreateMainActivityPendingIntent())
                .SetAutoCancel(true)
                .SetPriority(NotificationCompat.PriorityDefault)
                .Build()!;

            var notificationManager = (NotificationManager?)GetSystemService(NotificationService);
            notificationManager?.Notify(NotificationId + 1, finalNotification);

            // Re-arm the scheduler if scheduling is enabled. Either:
            //   - everything succeeded → normal next-run slot, retry counter reset
            //   - anything failed → 1-hour retry (up to MaxRetriesPerDay), then normal slot
            if (_settingsService?.IsScheduled() == true)
            {
                bool allSucceeded = success
                    && (_runResult?.FriendResults.Count == 0
                        || _runResult.FriendResults.All(r => r.Success));

                if (userStopped)
                {
                    // No retry and no retry budget used; also stop network-restore recovery.
                    _settingsService.SetLastRunFailed(false, null);
                    StreakScheduler.ScheduleNextRun(this);
                }
                else if (allSucceeded)
                {
                    _settingsService.ResetTodayRetryCount();
                    _settingsService.SetLastRunFailed(false, null);
                    StreakScheduler.ScheduleNextRun(this);
                }
                else
                {
                    var attempt = StreakScheduler.TryScheduleRetryOrGiveUp(this, SettingsService.FailureReasonSendError);
                    if (attempt > 0)
                        AppLog("SYSTEM", "-", $"Run had errors — scheduled hourly retry {attempt}/{SettingsService.MaxRetriesPerDay}");
                    else
                        AppLog("SYSTEM", "-", $"Run had errors — retry budget exhausted, normal next-run slot scheduled");
                }
            }

            AppLog("SYSTEM", "-", $"Run complete: {(success ? "Success" : message)}");
        }
        finally
        {
            // ── Clear the run-level mutex on ALL exit paths ──
            lock (_runLock)
            {
                _isRunning = false;
            }

            CleanupWebView();
            StopForeground(StopForegroundFlags.Remove);
            StopSelf();
        }
    }

    private string GetResultDisplayLabel(FriendMessageResult result)
    {
        var friend = _friendsToProcess?.FirstOrDefault(f => f.Id == result.FriendId);
        if (friend?.IsGroup == true)
            return string.IsNullOrWhiteSpace(friend.DisplayName) ? result.Username : friend.DisplayName;

        var username = friend?.Username;
        if (string.IsNullOrWhiteSpace(username))
            username = result.Username;
        return string.IsNullOrWhiteSpace(username) ? string.Empty : $"@{username}";
    }

    /// <summary>
    /// WebView client for handling page events
    /// </summary>
    [Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
    private class StreakWebViewClient : WebViewClient
    {
        private readonly StreakService _service;

        public StreakWebViewClient(StreakService service)
        {
            _service = service;
        }

        public override void OnPageFinished(WebView? view, string? url)
        {
            base.OnPageFinished(view, url);
            if (!string.IsNullOrEmpty(url))
            {
                _service.OnPageLoaded(url);
            }
        }

        public override bool OnRenderProcessGone(WebView? view, RenderProcessGoneDetail? detail)
        {
            _service.OnRendererGone();
            return true; // handled: do not kill the app process
        }

        public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request)
        {
            if (request?.Url is not null)
            {
                if ((request.Url.EncodedSchemeSpecificPart ?? "").StartsWith("//aweme"))
                {
                    return true;
                }
            }

            // The main frame may only visit TikTok, including its login and verification hosts.
            if (request?.IsForMainFrame == true)
            {
                return !(Uri.TryCreate(request.Url?.ToString(), UriKind.Absolute, out var uri) &&
                         (TikTokWebViewHelper.IsHttpsHostOf(uri, "tiktok.com") ||
                          TikTokWebViewHelper.IsHttpsHostOf(uri, "tiktokv.com")));
            }

            return false;
        }
    }

    /// <summary>
    /// JavaScript interface for communication from WebView
    /// </summary>
    [Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
    private class StreakJsInterface : Java.Lang.Object
    {
        private readonly StreakService _service;

        public StreakJsInterface(StreakService service)
        {
            _service = service;
        }

        [JavascriptInterface]
        [Export("onAttemptResult")]
        public void OnAttemptResult(string token, bool success, string error)
        {
            _service._mainHandler?.Post(() => _service.OnMessageResult(token, success, error));
        }

        // Runs synchronously, so the mark is stored before the page triggers the send.
        [JavascriptInterface]
        [Export("sending")]
        public void Sending(string friendId) => _service.OnSendStarting(friendId);

        [JavascriptInterface]
        [Export("log")]
        public void Log(string message)
        {
            var entry = $"[{DateTime.Now:HH:mm:ss}] {message}";
            lock (LogLock)
                StreakService._logs.Add(entry);
#if DEBUG
            global::Android.Util.Log.Debug("StreakJS", message);
#endif
        }
    }
}

