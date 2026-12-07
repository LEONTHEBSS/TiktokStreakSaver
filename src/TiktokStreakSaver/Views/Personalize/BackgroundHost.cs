using TiktokStreakSaver.Services;
using TiktokStreakSaver.Views.Backgrounds;

namespace TiktokStreakSaver.Views.Personalize;

/// <summary>Shows the selected background effect behind page content. Starts and stops itself.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class BackgroundHost : ContentView
{
    private BackgroundEffect _effect = BackgroundEffect.None;
    private readonly ContentView _slot = new();

    public BackgroundHost()
    {
        InputTransparent = true;
        Content = new Grid { Children = { _slot, new GrainView() } };
        _ = new ViewLifetime(this, Start, Stop);
    }

    private void Start()
    {
        var scale = ThemeService.MotionScale;
        var effect = scale > 0 ? ThemeService.Background : BackgroundEffect.None;
        if (effect != _effect)
        {
            Stop();
            _effect = effect;
            View? view = effect switch
            {
                BackgroundEffect.Embers => new EmberView(),
                BackgroundEffect.Aurora => new AuroraView(),
                BackgroundEffect.Starfield => new DepthFieldView(),
                BackgroundEffect.NeonGrid => new NeonGridView(),
                BackgroundEffect.Wireframe => new WireframeView(),
                _ => null
            };
            // Embers has no self-start; the others run from their own Loaded handler.
            if (view is EmberView added) added.Loaded += (_, _) => added.Start();
            _slot.Content = view;
        }

        _slot.Opacity = scale < 1 ? 0.6 : 1;
        if (_slot.Content is EmberView embers)
        {
            embers.Start();
        }
        else if (_slot.Content is AnimatedBackground animated)
        {
            animated.Speed = scale;
            if (animated.IsLoaded) animated.Refresh();
        }
    }

    private void Stop() => (_slot.Content as EmberView)?.Stop();
}
