using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views.Personalize;

/// <summary>
/// Calls <c>start</c> while a view is loaded and its page is showing (and again after every
/// personalization change), and <c>stop</c> otherwise. Keeps the static event from leaking views.
/// </summary>
internal sealed class ViewLifetime
{
    private readonly VisualElement _view;
    private readonly Action _start;
    private readonly Action _stop;
    private Page? _page;
    private bool _showing;

    public ViewLifetime(VisualElement view, Action start, Action? stop = null)
    {
        _view = view;
        _start = start;
        _stop = stop ?? (() => { });
        view.Loaded += OnLoaded;
        view.Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        Detach();

        Element? parent = _view.Parent;
        while (parent != null && parent is not Page)
            parent = parent.Parent;
        _page = parent as Page;
        if (_page != null)
        {
            _page.Appearing += OnAppearing;
            _page.Disappearing += OnDisappearing;
        }

        ThemeService.Changed += OnChanged;
        _showing = true;
        _start();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        Detach();
        _showing = false;
        _stop();
    }

    private void Detach()
    {
        ThemeService.Changed -= OnChanged;
        if (_page == null) return;
        _page.Appearing -= OnAppearing;
        _page.Disappearing -= OnDisappearing;
        _page = null;
    }

    private void OnAppearing(object? sender, EventArgs e)
    {
        _showing = true;
        _start();
    }

    private void OnDisappearing(object? sender, EventArgs e)
    {
        _showing = false;
        _stop();
    }

    private void OnChanged(object? sender, EventArgs e)
    {
        if (_showing) _start();
    }
}
