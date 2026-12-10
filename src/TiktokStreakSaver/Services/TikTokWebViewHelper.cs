namespace TiktokStreakSaver.Services;

/// <summary>
/// TikTok WebView configuration and login detection.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class TikTokWebViewHelper
{
    public const string LoginUrl = "https://www.tiktok.com/login";
    public const string MessagesUrl = "https://www.tiktok.com/messages";

    [Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
    public class LoginStatusResult
    {
        public bool IsLoggedIn { get; set; }
        public string Url { get; set; } = string.Empty;
        public bool IsValidUrl { get; set; }
    }

    /// <summary>True for an https URL on tiktok.com or one of its subdomains.</summary>
    public static bool IsTikTokHttpsUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && IsHttpsHostOf(uri, "tiktok.com");

    public static bool IsHttpsHostOf(Uri uri, string domain) =>
        uri.Scheme == Uri.UriSchemeHttps &&
        (uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
         uri.Host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));

    /// <summary>Stop loading and release the login WebView so TikTok video/audio does not continue in the background.</summary>
    public static void TearDownLoginWebView(WebView webView)
    {
#if ANDROID
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (webView.Handler?.PlatformView is Android.Webkit.WebView awv)
            {
                awv.StopLoading();
                awv.OnPause();
                awv.LoadUrl("about:blank");
            }
            webView.Source = null;
            webView.Handler?.DisconnectHandler();
        });
#elif IOS
        Platforms.iOS.Services.IosWebViewConfigurator.TearDownLoginWebView(webView);
#else
        webView.Source = null;
#endif
    }

    public static void ConfigureWebView(WebView webView, string? customUserAgent = null)
    {
#if ANDROID
        MainThread.BeginInvokeOnMainThread(() =>
        {
            TryConfigureWebView(webView, customUserAgent);
        });
#elif IOS
        Platforms.iOS.Services.IosWebViewConfigurator.Configure(webView, customUserAgent);
#endif
    }

    /// <summary>
    /// Configures the platform WebView synchronously when its handler is ready.
    /// </summary>
    public static bool TryConfigureWebView(WebView webView, string? customUserAgent = null)
    {
#if ANDROID
        if (webView.Handler?.PlatformView is not Android.Webkit.WebView androidWebView)
            return false;

        ConfigureAndroidWebView(androidWebView, customUserAgent);
        return true;
#elif IOS
        return Platforms.iOS.Services.IosWebViewConfigurator.TryConfigure(webView, customUserAgent);
#else
        return false;
#endif
    }

#if ANDROID
    public static void ConfigureAndroidWebView(Android.Webkit.WebView webView, string? customUserAgent = null)
    {
        webView.Settings.JavaScriptEnabled = true;
        webView.Settings.DomStorageEnabled = true;
        webView.Settings.DatabaseEnabled = true;
        webView.Settings.CacheMode = Android.Webkit.CacheModes.Normal;
        webView.Settings.UserAgentString = string.IsNullOrEmpty(customUserAgent)
            ? GetDefaultUserAgent()
            : customUserAgent;

        var cookieManager = Android.Webkit.CookieManager.Instance;
        cookieManager?.SetAcceptCookie(true);
        cookieManager?.SetAcceptThirdPartyCookies(webView, true);
    }

    public static void FlushCookies() => Android.Webkit.CookieManager.Instance?.Flush();

    private static bool HasNamedValue(string cookies, string name) =>
        cookies.Split(';').Select(c => c.Trim()).Any(c => c.StartsWith(name + "=", StringComparison.Ordinal) && c.Length > name.Length + 1);

    /// <summary>
    /// Asks TikTok whether the cookies belong to a signed-in account.
    /// true = account confirmed, false = TikTok rejected the session, null = could not tell (network/format).
    /// </summary>
    public static async Task<bool?> VerifySessionAsync(SessionService session)
    {
        try
        {
            var cookie = Android.Webkit.CookieManager.Instance?.GetCookie("https://www.tiktok.com") ?? "";
            using var http = new HttpClient(new HttpClientHandler { UseCookies = false }) { Timeout = TimeSpan.FromSeconds(8) };
            using var req = new HttpRequestMessage(HttpMethod.Get,
                "https://www.tiktok.com/passport/web/account/info/?aid=1459&app_language=en&app_name=tiktok_web&device_platform=web_pc");
            req.Headers.TryAddWithoutValidation("Cookie", cookie);
            req.Headers.TryAddWithoutValidation("User-Agent", AppConstants.DesktopChromeUserAgent);
            req.Headers.TryAddWithoutValidation("Referer", "https://www.tiktok.com/");
            using var res = await http.SendAsync(req);
            using var doc = System.Text.Json.JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            if (root.TryGetProperty("data", out var data) && data.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                foreach (var key in new[] { "user_id_str", "user_id" })
                    if (data.TryGetProperty(key, out var id) && id.ToString() is { Length: > 0 } s && s != "0")
                    {
                        if (data.TryGetProperty("username", out var u) && u.GetString() is { Length: > 0 } handle)
                            session.SetDisplayName("@" + handle.TrimStart('@'));
                        return true;
                    }
            }
            if (root.TryGetProperty("message", out var m) && m.GetString() == "error") return false;
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"VerifySession: {ex.Message}");
            return null;
        }
    }

    public static bool HasValidSessionCookie()
    {
        try
        {
            var cookieManager = Android.Webkit.CookieManager.Instance;
            if (cookieManager == null) return false;

            string cookies1 = cookieManager.GetCookie("https://www.tiktok.com") ?? string.Empty;
            string cookies2 = cookieManager.GetCookie("https://tiktok.com") ?? string.Empty;

            return HasNamedValue(cookies1, "sessionid") || HasNamedValue(cookies2, "sessionid");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error checking session cookie: {ex.Message}");
            return false;
        }
    }

    public static void ClearAllCookies()
    {
        try
        {
            var cookieManager = Android.Webkit.CookieManager.Instance;
            if (cookieManager != null)
            {
                cookieManager.RemoveAllCookies(null);
                cookieManager.Flush();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error clearing cookies: {ex.Message}");
        }
    }
#elif IOS
    public static bool HasValidSessionCookie() =>
        Platforms.iOS.Services.IosWebViewConfigurator.HasValidSessionCookie();

    public static Task<bool> HasValidSessionCookieAsync(WebView? webView = null) =>
        Platforms.iOS.Services.IosWebViewConfigurator.HasValidSessionCookieInWebViewAsync(webView);

    public static void ClearAllCookies()
    {
        Platforms.iOS.Services.IosWebViewConfigurator.ClearCookies();
    }
#else
    public static bool HasValidSessionCookie() => false;
    public static void ClearAllCookies() { }
#endif

    public static string GetDefaultUserAgent() =>
        "Mozilla/5.0 (Linux; Android 10; Mobile) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36";

    public static LoginStatusResult CheckLoginStatus(string? url)
    {
        var result = new LoginStatusResult { Url = url ?? string.Empty };

        if (string.IsNullOrEmpty(url))
        {
            result.IsValidUrl = false;
            result.IsLoggedIn = false;
            return result;
        }

        var urlLower = url.ToLower();
        if (!urlLower.StartsWith("http"))
        {
            result.IsValidUrl = false;
            result.IsLoggedIn = false;
            return result;
        }

        result.IsValidUrl = true;
        if (urlLower.Contains("/login"))
        {
            result.IsLoggedIn = false;
            return result;
        }

        if (urlLower.Contains("tiktok.com/messages") ||
            urlLower.Contains("tiktok.com/business-suite") ||
            urlLower.Contains("tiktok.com/foryou") ||
            urlLower.Contains("tiktok.com/@"))
        {
            result.IsLoggedIn = true;
            return result;
        }

        result.IsLoggedIn = false;
        return result;
    }

    public static void UpdateSessionStatus(SessionService sessionService, bool isLoggedIn)
    {
#if IOS
        if (isLoggedIn)
        {
            if (!sessionService.TrySetSessionValid(true, out _))
                sessionService.SetSessionValid(true);
            Storage.AppStorageProvider.Current.SetBool(AppConstants.AuthRequiredKey, false);
            return;
        }

        sessionService.TrySetSessionValid(false, out _);
#elif ANDROID
        sessionService.SetSessionValid(isLoggedIn);
        if (isLoggedIn)
            FlushCookies();
#else
        sessionService.SetSessionValid(isLoggedIn);
#endif
    }
}
