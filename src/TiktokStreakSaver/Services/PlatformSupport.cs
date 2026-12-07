namespace TiktokStreakSaver.Services;

/// <summary>What the current platform can really do, so the UI never pretends.</summary>
public static class PlatformSupport
{
    private static bool IsDesktop => OperatingSystem.IsWindows() || OperatingSystem.IsMacCatalyst();

    public static string PlatformName =>
        OperatingSystem.IsWindows() ? "Windows" : OperatingSystem.IsMacCatalyst() ? "Mac" : "iPhone";

    /// <summary>TikTok login, chat import and sending are not implemented on Windows or Mac yet.</summary>
    public static bool CanUseTikTok => !IsDesktop;

    /// <summary>On iPhone, sending needs the native StreakEngine, which unsigned builds do not contain.</summary>
    public static bool CanSend =>
#if IOS && !MACCATALYST
        File.Exists(Path.Combine(Foundation.NSBundle.MainBundle.BundlePath, "Frameworks", "StreakEngine.framework", "StreakEngine"));
#else
        CanUseTikTok;
#endif

    public static string TikTokNotReady => IsDesktop
        ? $"TikTok login, chat import and sending are not available in the {PlatformName} version yet. " +
          "Nothing is sent from this computer. Use the Android app for now."
        : "Sending is not available in this iPhone build. Nothing is sent. Use the Android app for now.";
}