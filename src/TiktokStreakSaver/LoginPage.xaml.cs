using TiktokStreakSaver.Services;
using TiktokStreakSaver.Services.Storage;

namespace TiktokStreakSaver;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class LoginPage : ContentPage
{
    private readonly SessionService _sessionService;
    private readonly SettingsService _settingsService;
    private bool _isLoggedIn;
    private bool _webViewTornDown;
    private bool _completionInProgress;
    private EventHandler? _webViewHandlerChanged;

    public LoginPage()
    {
        InitializeComponent();
        _sessionService = new SessionService();
        _settingsService = new SettingsService();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _ = Views.Motion.EnterAsync(LoginHeader, -12);
        _ = Views.Motion.EnterAsync(LoginActions, 20);
        _webViewTornDown = false;
        _isLoggedIn = false;
        _completionInProgress = false;
        TitleLabel.Text = T("התחברות ל-TikTok", "Sign in to TikTok");
        GuideLabel.Text = T(
            "התחברות עם Google או Facebook לא עובדת בדפדפן מובנה (Google חוסמת אותה). השתמשו בקוד QR של TikTok, או במספר טלפון / אימייל / שם משתמש עם סיסמה. נרשמתם דרך Google או Facebook? באפליקציית TikTok: פרופיל > תפריט > הגדרות ופרטיות > חשבון > סיסמה, הגדירו סיסמה והתחברו כאן עם האימייל או הטלפון.",
            "Google and Facebook sign-in does not work inside an embedded browser (Google blocks it). Use the TikTok QR code, or phone / email / username with a password. Signed up with Google or Facebook? In the TikTok app: Profile > menu > Settings and privacy > Account > Password, set a password, then sign in here with your email or phone.");
        BackButton.Text = T("חזרה", "Back");
        RefreshButton.Text = T("רענון", "Refresh");
        LoadingLabel.Text = T("טוען את TikTok...", "Loading TikTok...");
        SetStatus(T("לא מחובר עדיין", "Not signed in yet"));
        LoadTikTok();
        StartPolling();
        await CheckSessionAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _poll?.Stop();
        TearDownLoginWebView();
    }

    private static string T(string he, string en) => Services.Loc.Hebrew ? he : en;
    private IDispatcherTimer? _poll;
    private bool _checking;

    private void SetStatus(string text) => StatusLabel.Text = text;

    /// <summary>TikTok signs in with XHR and often never navigates, so the page is polled until a real session is verified.</summary>
    private void StartPolling()
    {
        _poll?.Stop();
        _poll = Dispatcher.CreateTimer();
        _poll.Interval = TimeSpan.FromSeconds(2);
        _poll.Tick += async (_, _) => await CheckSessionAsync();
        _poll.Start();
    }

    private async Task CheckSessionAsync()
    {
        if (_isLoggedIn || _completionInProgress || _checking) return;
        _checking = true;
        try
        {
#if ANDROID
            if (!TikTokWebViewHelper.HasValidSessionCookie())
            {
                SetStatus(T("לא מחובר עדיין", "Not signed in yet"));
                return;
            }
            SetStatus(T("בודק שההתחברות אמיתית…", "Verifying your sign-in…"));
            var verdict = await TikTokWebViewHelper.VerifySessionAsync(_sessionService);
            if (verdict == false)
            {
                SetStatus(T("TikTok עוד לא אישר את ההתחברות. המשיכו להתחבר בדף.", "TikTok has not accepted the sign-in yet. Keep signing in on the page."));
                return;
            }
            _isLoggedIn = true;
            SetStatus(T("מחובר ✓", "Signed in ✓"));
            await Done(showSuccessAlert: false);
#endif
        }
        finally { _checking = false; }
    }

    private void LoadTikTok()
    {
        LoadingOverlay.IsVisible = true;

        var desktopUa = AppConstants.DesktopChromeUserAgent;
#if ANDROID || IOS
        _sessionService.SetLoginUserAgent(desktopUa);

        if (TikTokWebViewHelper.TryConfigureWebView(TikTokWebView, desktopUa))
        {
            TikTokWebView.Source = TikTokWebViewHelper.LoginUrl;
            return;
        }

        _webViewHandlerChanged = (_, _) =>
        {
            if (_webViewTornDown ||
                !TikTokWebViewHelper.TryConfigureWebView(TikTokWebView, desktopUa))
                return;

            TikTokWebView.HandlerChanged -= _webViewHandlerChanged;
            _webViewHandlerChanged = null;
            TikTokWebView.Source = TikTokWebViewHelper.LoginUrl;
        };
        TikTokWebView.HandlerChanged += _webViewHandlerChanged;
#else
        TikTokWebView.Source = TikTokWebViewHelper.LoginUrl;
#endif
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        // Google and Facebook refuse embedded browsers; say so instead of showing their error page.
        if (Uri.TryCreate(e.Url, UriKind.Absolute, out var target) &&
            (TikTokWebViewHelper.IsHttpsHostOf(target, "accounts.google.com") ||
             TikTokWebViewHelper.IsHttpsHostOf(target, "facebook.com")))
        {
            e.Cancel = true;
            SetStatus(T("Google/Facebook לא נתמכים כאן. התחברו עם QR או סיסמה.", "Google/Facebook are not supported here. Use QR or a password."));
            return;
        }

        // http(s) navigations are real pages. Custom schemes (snssdk://, intent://)
        // crash or white-screen the Android WebView with ERR_UNKNOWN_URL_SCHEME.
        if (e.Url != null && e.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            return;

        e.Cancel = true;

        const string key = "params_url=";
        var idx = e.Url?.IndexOf(key, StringComparison.Ordinal) ?? -1;
        if (idx < 0 || e.Url == null)
            return;

        var rest = e.Url.Substring(idx + key.Length);
        var amp = rest.IndexOf('&');
        if (amp > 0)
            rest = rest.Substring(0, amp);

        var decoded = Uri.UnescapeDataString(rest);
        if (TikTokWebViewHelper.IsTikTokHttpsUrl(decoded))
            TikTokWebView.Source = decoded;
    }

    private async Task TryCompleteExistingSessionAsync()
    {
        await Task.Delay(800);
        if (_isLoggedIn || _completionInProgress)
            return;

#if IOS
        Platforms.iOS.Services.IosWebViewConfigurator.AttachWebView(TikTokWebView);
        if (!await TikTokWebViewHelper.HasValidSessionCookieAsync(TikTokWebView))
            return;

        _isLoggedIn = true;
        await Platforms.iOS.Services.IosWebViewConfigurator.ExportCookiesFromCurrentWebViewAsync();
        await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        await Done(showSuccessAlert: false);
#elif ANDROID
        if (!TikTokWebViewHelper.HasValidSessionCookie())
            return;

        _isLoggedIn = true;
        await Done(showSuccessAlert: false);
#endif
    }

    private async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (_isLoggedIn || _completionInProgress) return;
        LoadingOverlay.IsVisible = false;

        bool hasSession;
#if IOS
        Platforms.iOS.Services.IosWebViewConfigurator.AttachWebView(TikTokWebView);
        hasSession = await TikTokWebViewHelper.HasValidSessionCookieAsync(TikTokWebView);
        if (!hasSession && TikTokWebViewHelper.CheckLoginStatus(e.Url).IsLoggedIn)
        {
            await Task.Delay(400);
            hasSession = await TikTokWebViewHelper.HasValidSessionCookieAsync(TikTokWebView);
        }
        if (!hasSession)
            return;

        _isLoggedIn = true;
        await Platforms.iOS.Services.IosWebViewConfigurator.ExportCookiesFromCurrentWebViewAsync();
        await Done();
#else
        hasSession = false;
#if ANDROID
        if (TikTokWebView.Handler?.PlatformView is Android.Webkit.WebView web)
            web.EvaluateJavascript(HideSocialScript, null);
#endif
        await CheckSessionAsync();
#endif
    }

    // Google and Facebook refuse embedded browsers, so their buttons are hidden here (nothing is spoofed).
    private const string HideSocialScript = """
        (function(){
          if(window.__ssHide)return; window.__ssHide=1;
          var re=/google|facebook/i, both=function(t){return /google/i.test(t)&&/facebook/i.test(t)};
          var run=function(){
            document.querySelectorAll('div,a,button').forEach(function(el){
              var t=el.textContent||''; if(t.length>70||!re.test(t)||!el.querySelector('svg,img'))return;
              var n=el; while(n.parentElement&&!both(n.parentElement.textContent||'')&&(n.parentElement.textContent||'').length<90)n=n.parentElement;
              n.style.display='none';
            });
          };
          run(); new MutationObserver(run).observe(document.body,{childList:true,subtree:true});
        })();
        """;

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (TikTokWebView.CanGoBack)
            TikTokWebView.GoBack();
        else
            await LeaveLoginPageAsync();
    }

    private void OnRefreshClicked(object? sender, EventArgs e)
    {
        LoadingOverlay.IsVisible = true;
        TikTokWebView.Reload();
    }

    private void TearDownLoginWebView()
    {
        if (_webViewTornDown)
            return;
        _webViewTornDown = true;
        if (_webViewHandlerChanged != null)
        {
            TikTokWebView.HandlerChanged -= _webViewHandlerChanged;
            _webViewHandlerChanged = null;
        }
        TikTokWebViewHelper.TearDownLoginWebView(TikTokWebView);
    }

    private async Task Done(bool showSuccessAlert = true)
    {
        if (_completionInProgress)
            return;
        _completionInProgress = true;

        if (_isLoggedIn)
        {
#if ANDROID
            TikTokWebViewHelper.FlushCookies();
#endif
            if (!_sessionService.TrySetSessionValid(true, out var persistError))
            {
                _completionInProgress = false;
                await DisplayAlert("Could Not Save Session",
                    persistError ?? "Login succeeded but session state did not persist on this device.", "OK");
                return;
            }

            AppStorageProvider.Current.SetBool(AppConstants.AuthRequiredKey, false);

            bool justEnabled = false;
            if (!_settingsService.IsScheduled())
            {
#if ANDROID
                var context = Platform.CurrentActivity ?? Android.App.Application.Context;
                TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
#endif
                justEnabled = true;
            }

            SessionState.NotifyChanged();

            if (showSuccessAlert)
            {
                var body = justEnabled
#if IOS
                    ? "You're logged in to TikTok! Set up a daily Shortcut (see Settings) to run streaks automatically."
#else
                    ? "You're logged in to TikTok! Background automation has been enabled — your streaks will run on the schedule set in Settings."
#endif
                    : "You're logged in to TikTok! The app will use this session for streak messaging.";
                await DisplayAlert("Logged In", body, "OK");
            }

            await LeaveLoginPageAsync();
        }
        else
        {
            _sessionService.TrySetSessionValid(false, out _);
            await DisplayAlert("Not Logged In",
                "Please login to TikTok first before continuing.", "OK");
            _completionInProgress = false;
        }
    }

    private async Task LeaveLoginPageAsync()
    {
        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
        else if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
        else if (Shell.Current != null)
            await Shell.Current.GoToAsync("//DashboardPage");
    }
}
