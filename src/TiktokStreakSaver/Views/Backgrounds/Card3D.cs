namespace TiktokStreakSaver.Views.Backgrounds;

public enum CardEntrance
{
    None,
    Tilt,
    Flip
}

/// <summary>
/// Attached behaviour: bg:Card3D.Entrance="Tilt|Flip" plays a 3D entrance each time the view loads.
/// bg:Card3D.Delay (ms) staggers neighbouring cards.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class Card3D
{
    public static readonly BindableProperty EntranceProperty =
        BindableProperty.CreateAttached("Entrance", typeof(CardEntrance), typeof(Card3D), CardEntrance.None,
            propertyChanged: OnEntranceChanged);

    public static readonly BindableProperty DelayProperty =
        BindableProperty.CreateAttached("Delay", typeof(int), typeof(Card3D), 0);

    // Present only while an entrance is running; holds the opacity to return to.
    private static readonly BindableProperty RunProperty =
        BindableProperty.CreateAttached("Run", typeof(Run), typeof(Card3D), null);

    private sealed class Run
    {
        public double Opacity;
    }

    public static CardEntrance GetEntrance(BindableObject view) => (CardEntrance)view.GetValue(EntranceProperty);

    public static void SetEntrance(BindableObject view, CardEntrance value) => view.SetValue(EntranceProperty, value);

    public static int GetDelay(BindableObject view) => (int)view.GetValue(DelayProperty);

    public static void SetDelay(BindableObject view, int value) => view.SetValue(DelayProperty, value);

    private static void OnEntranceChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not VisualElement element) return;
        element.Loaded -= OnLoaded;
        element.Unloaded -= OnUnloaded;
        if (newValue is CardEntrance entrance && entrance != CardEntrance.None)
        {
            element.Loaded += OnLoaded;
            element.Unloaded += OnUnloaded;
        }
    }

    private static async void OnLoaded(object? sender, EventArgs e)
    {
        if (sender is not VisualElement element || !FxSettings.Enabled) return;

        Finish(element);
        var run = new Run { Opacity = element.Opacity };
        element.SetValue(RunProperty, run);

        var flip = GetEntrance(element) == CardEntrance.Flip;
        element.Opacity = 0;
        element.Scale = 0.9;
        element.RotationX = flip ? 0 : 35;
        element.RotationY = flip ? -90 : -12;
        element.TranslationY = flip ? 0 : 40;

        var delay = GetDelay(element);
        if (delay > 0)
            await Task.Delay(delay);
        if (!ReferenceEquals(element.GetValue(RunProperty), run)) return;

        var length = flip ? 600u : 520u;
        await Task.WhenAll(
            element.FadeTo(run.Opacity, length / 2, Easing.CubicOut),
            element.ScaleTo(1, length, Easing.CubicOut),
            element.RotateXTo(0, length, Easing.CubicOut),
            element.RotateYTo(0, length, flip ? Easing.SpringOut : Easing.CubicOut),
            element.TranslateTo(0, 0, length, Easing.CubicOut));

        if (ReferenceEquals(element.GetValue(RunProperty), run))
            Finish(element);
    }

    private static void OnUnloaded(object? sender, EventArgs e)
    {
        if (sender is VisualElement element)
            Finish(element);
    }

    /// <summary>Ends a running entrance and puts the element in its resting state.</summary>
    private static void Finish(VisualElement element)
    {
        if (element.GetValue(RunProperty) is not Run run) return;
        element.SetValue(RunProperty, null);
        element.CancelAnimations();
        element.Opacity = run.Opacity;
        element.Scale = 1;
        element.RotationX = 0;
        element.RotationY = 0;
        element.TranslationY = 0;
    }
}
