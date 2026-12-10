using System.Text.Json;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

/// <summary>
/// Shows one friend's real TikTok conversation (and the streak flame TikTok draws there).
/// Opened only by a tap. Only https tiktok.com pages may load; no native bridge is attached.
/// </summary>
public class ChatViewPage : ContentPage
{
    private readonly WebView _web = new();
    private readonly string _name;
    private readonly string? _userAgent;
    private bool _opened;

    public ChatViewPage(string name, string? userAgent)
    {
        _name = name;
        _userAgent = userAgent;
        Shell.SetNavBarIsVisible(this, false);
        NavigationPage.SetHasNavigationBar(this, false);
        BackgroundColor = Color.FromArgb("#080612");

        var title = new Label
        {
            Text = name, TextColor = Colors.White, FontSize = 18, FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation
        };
        var close = new Button
        {
            Text = Loc.Hebrew ? "סגירה" : "Close", BackgroundColor = Color.FromArgb("#2a1450"),
            TextColor = Colors.White, CornerRadius = 22, HeightRequest = 44, Padding = new Thickness(18, 0)
        };
        close.Clicked += async (_, _) => await Navigation.PopAsync();
        var bar = new Grid { Padding = new Thickness(16, 10), ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        bar.Add(title, 0);
        bar.Add(close, 1);

        _web.Navigating += OnNavigating;
        _web.Navigated += OnNavigated;
        _web.HandlerChanged += (_, _) => Configure();

        var grid = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        grid.Add(bar, 0);
        grid.Add(_web, 0, 1);
        Grid.SetRow(_web, 1);
        Content = grid;
    }

    private bool _configured;

    private void Configure()
    {
#if ANDROID
        if (_configured || _web.Handler?.PlatformView is not Android.Webkit.WebView web) return;
        _configured = true;
        TikTokWebViewHelper.ConfigureAndroidWebView(web, string.IsNullOrEmpty(_userAgent) ? AppConstants.DesktopChromeUserAgent : _userAgent);
        web.Settings.UseWideViewPort = true;
        web.Settings.LoadWithOverviewMode = true;
        web.Settings.BuiltInZoomControls = true;
        web.Settings.DisplayZoomControls = false;
        _web.Source = TikTokWebViewHelper.MessagesUrl + "?lang=en";
#elif IOS
        if (_configured || _web.Handler?.PlatformView is not WebKit.WKWebView) return;
        _configured = true;
        TikTokWebViewHelper.TryConfigureWebView(_web, string.IsNullOrEmpty(_userAgent) ? AppConstants.DesktopChromeUserAgent : _userAgent);
        _web.Source = TikTokWebViewHelper.MessagesUrl + "?lang=en";
#endif
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        TikTokWebViewHelper.TearDownLoginWebView(_web);
    }

    private static void OnNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!TikTokWebViewHelper.IsTikTokHttpsUrl(e.Url) && e.Url != "about:blank")
            e.Cancel = true;
    }

    private void OnNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (_opened || !TikTokWebViewHelper.IsTikTokHttpsUrl(e.Url)) return;
        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var uri) || !uri.AbsolutePath.StartsWith("/messages", StringComparison.Ordinal)) return;
        // Clicks the one conversation whose name matches exactly. Reads and types nothing else.
        var script =
            "(function(n){var t=0,go=function(){var rows=document.querySelectorAll('[data-e2e*=\"conversation-item\"],[data-e2e*=\"chat-list-item\"]');" +
            "for(var i=0;i<rows.length;i++){var el=rows[i].querySelector('[data-e2e*=\"nickname\"]');if(el&&el.textContent.trim()===n){rows[i].click();return;}}" +
            "if(++t<30)setTimeout(go,1000);};go();})(" + JsonSerializer.Serialize(_name) + ");";
#if ANDROID
        if (_web.Handler?.PlatformView is not Android.Webkit.WebView web) return;
        _opened = true;
        web.EvaluateJavascript(script, null);
#elif IOS
        if (_web.Handler?.PlatformView is not WebKit.WKWebView web) return;
        _opened = true;
        web.EvaluateJavaScript(script, (_, _) => { });
#endif
    }
}
