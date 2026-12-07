using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace TiktokStreakSaver.WinUI;

/// <summary>Desktop behaviour: sensible window size, centred content column, keyboard shortcuts.</summary>
internal static class DesktopUi
{
    private const double ContentWidth = 760;
    private static readonly string[] Tabs =
        { "DashboardPage", "HistoryPage", "FriendsPage", "AchievementsPage", "ProfilePage" };

    public static void Configure()
    {
        PageHandler.Mapper.AppendToMapping("DesktopColumn", (_, view) =>
        {
            if (view is ContentPage { Content: { } content })
                content.MaximumWidthRequest = ContentWidth;
        });

        WindowHandler.Mapper.AppendToMapping("DesktopWindow", (handler, view) =>
        {
            if (view is Window window)
            {
                window.Width = 1100;
                window.Height = 820;
                window.MinimumWidth = 480;
                window.MinimumHeight = 600;
            }
            handler.PlatformView.Activated += (_, _) => AddShortcuts(handler.PlatformView);
        });
    }

    // Ctrl+1..5 switches tabs.
    private static void AddShortcuts(Microsoft.UI.Xaml.Window window)
    {
        if (window.Content is not { } root || root.KeyboardAccelerators.Count > 0) return;
        root.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
        for (var i = 0; i < Tabs.Length; i++)
        {
            var route = Tabs[i];
            var key = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Modifiers = VirtualKeyModifiers.Control, Key = VirtualKey.Number1 + i };
            key.Invoked += async (_, e) =>
            {
                e.Handled = true;
                if (Shell.Current != null) await Shell.Current.GoToAsync($"//{route}");
            };
            root.KeyboardAccelerators.Add(key);
        }
    }
}