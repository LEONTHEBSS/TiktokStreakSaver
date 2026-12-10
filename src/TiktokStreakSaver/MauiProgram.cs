using Microsoft.Extensions.Logging;

namespace TiktokStreakSaver;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("Inter-Regular.ttf", "InterRegular");
                fonts.AddFont("Inter-Medium.ttf", "InterMedium");
                fonts.AddFont("Inter-SemiBold.ttf", "InterSemiBold");
                fonts.AddFont("Inter-Bold.ttf", "InterBold");
                fonts.AddFont("Rubik-400.ttf", "RubikRegular");
                fonts.AddFont("Rubik-600.ttf", "RubikSemi");
                fonts.AddFont("Rubik-900.ttf", "RubikBlack");
                fonts.AddFont("Heebo-300.ttf", "HeeboLight");
                fonts.AddFont("Heebo-600.ttf", "HeeboSemi");
                fonts.AddFont("Assistant-400.ttf", "AssistantRegular");
                fonts.AddFont("Assistant-700.ttf", "AssistantBold");
                fonts.AddFont("SecularOne-400.ttf", "SecularOne");
                fonts.AddFont("Karantina-700.ttf", "Karantina");
            })
            .ConfigureMauiHandlers(handlers =>
            {
#if ANDROID
                handlers.AddHandler<Entry, Microsoft.Maui.Handlers.EntryHandler>();
                handlers.AddHandler<Editor, Microsoft.Maui.Handlers.EditorHandler>();

                Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
                {
                    handler.PlatformView.BackgroundTintList =
                        Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                });

                Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
                {
                    handler.PlatformView.BackgroundTintList =
                        Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                });
#endif
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
