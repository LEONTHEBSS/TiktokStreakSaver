using Android.App;
using Android.Content;
using TiktokStreakSaver;
using TiktokStreakSaver.Services;
using TiktokStreakSaver.Platforms.Android;

namespace TiktokStreakSaver.Platforms.Android.Receivers;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
[BroadcastReceiver(Name = AppConstants.PackageName + ".Receivers.BootReceiver", Enabled = true, Exported = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted, "android.intent.action.QUICKBOOT_POWERON", Intent.ActionMyPackageReplaced })]
public class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context == null || intent == null) return;

        if (intent.Action == Intent.ActionBootCompleted || 
            intent.Action == "android.intent.action.QUICKBOOT_POWERON" ||
            intent.Action == Intent.ActionMyPackageReplaced)
        {
            // No-op unless scheduling was enabled.
            StreakScheduler.Resync(context);

            // The daily reminder is independent of the streak run alarm, so re-arm it too.
            DailyReminderScheduler.Sync(context);
        }
    }
}



