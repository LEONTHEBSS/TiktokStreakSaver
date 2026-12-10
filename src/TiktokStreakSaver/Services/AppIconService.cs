#if ANDROID
using Android.Content;
using Android.Content.PM;
#endif

namespace TiktokStreakSaver.Services;

public sealed record AppIconOption(string Key, string Name, string Alias, string Resource);

/// <summary>
/// Launcher icon choice, implemented with the activity-alias entries in AndroidManifest.xml.
/// A choice is saved at once but applied when the app goes to the background, because Android
/// may close the visible task when the alias that started it is disabled.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class AppIconService
{
    private const string PendingKey = "ui_app_icon_pending";

    // The first entry is the manifest default (enabled="true"). Aliases must never change once released.
    public static readonly IReadOnlyList<AppIconOption> Options = new[]
    {
        new AppIconOption("classic", "Classic", "crc64c4b8419800b8e0ab.MainActivity", "appicon"),
        new AppIconOption("gold", "Gold", AppConstants.PackageName + ".IconGold", "ic_flame_gold"),
        new AppIconOption("azure", "Azure", AppConstants.PackageName + ".IconAzure", "ic_flame_azure"),
        new AppIconOption("solar", "Solar", AppConstants.PackageName + ".IconSolar", "ic_flame_solar"),
        new AppIconOption("minimal", "Minimal", AppConstants.PackageName + ".IconMinimal", "ic_flame_minimal"),
    };

    public static bool IsSupported => OperatingSystem.IsAndroid();

    /// <summary>The user's choice, including one not applied yet.</summary>
    public static string SelectedKey
    {
        get
        {
            var pending = Preferences.Default.Get(PendingKey, string.Empty);
            if (Options.Any(o => o.Key == pending)) return pending;
#if ANDROID
            try
            {
                return (Options.FirstOrDefault(IsEnabled) ?? Options[0]).Key;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AppIconService: read failed: {ex.Message}");
            }
#endif
            return Options[0].Key;
        }
    }

    public static void Select(string key)
    {
        if (!IsSupported || !Options.Any(o => o.Key == key)) return;
        Preferences.Default.Set(PendingKey, key);
        HookWindow();
    }

    /// <summary>
    /// Call on startup, on the main thread. Repairs a state with no or several launcher entries
    /// and re-arms a choice that was not applied before the process ended.
    /// </summary>
    public static void EnsureValid(Window? window = null)
    {
#if ANDROID
        try
        {
            if (Options.Count(IsEnabled) != 1) Apply(SelectedKey);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"AppIconService: repair failed: {ex.Message}");
        }
#endif
        if (Preferences.Default.ContainsKey(PendingKey)) HookWindow(window);
    }

    private static void HookWindow(Window? window = null)
    {
        window ??= Application.Current?.Windows.FirstOrDefault();
        if (window == null) return;
        window.Stopped -= OnStopped;
        window.Stopped += OnStopped;
    }

    private static void OnStopped(object? sender, EventArgs e)
    {
        var key = Preferences.Default.Get(PendingKey, string.Empty);
        if (key.Length == 0) return;
#if ANDROID
        try
        {
            Apply(key);
            Preferences.Default.Remove(PendingKey);
        }
        catch (Exception ex)
        {
            // Stays pending and is retried the next time the app is stopped.
            System.Diagnostics.Debug.WriteLine($"AppIconService: apply failed: {ex.Message}");
        }
#endif
    }

#if ANDROID
    private static Context AppContext => global::Android.App.Application.Context;

    private static ComponentName Component(AppIconOption option) => new(AppContext.PackageName!, option.Alias);

    private static bool IsEnabled(AppIconOption option) =>
        AppContext.PackageManager!.GetComponentEnabledSetting(Component(option)) switch
        {
            ComponentEnabledState.Enabled => true,
            ComponentEnabledState.Default => option.Key == Options[0].Key,
            _ => false
        };

    private static void Apply(string key)
    {
        var manager = AppContext.PackageManager!;
        var target = Options.FirstOrDefault(o => o.Key == key) ?? Options[0];

        // Enable the target first so there is never a moment with no launcher entry.
        // A failure here throws before anything is disabled.
        manager.SetComponentEnabledSetting(Component(target), ComponentEnabledState.Enabled, ComponentEnableOption.DontKillApp);

        foreach (var other in Options.Where(o => o != target && IsEnabled(o)))
            manager.SetComponentEnabledSetting(Component(other), ComponentEnabledState.Disabled, ComponentEnableOption.DontKillApp);
    }
#endif
}
