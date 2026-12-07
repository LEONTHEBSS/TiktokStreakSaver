using Microsoft.Maui.Controls.Shapes;

namespace TiktokStreakSaver.Views.Personalize;

/// <summary>
/// p:Corners.Radius="{DynamicResource RadiusCard}" on a Border. Each Border gets its own
/// RoundRectangle, so no shape instance is shared between views.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class Corners
{
    public static readonly BindableProperty RadiusProperty =
        BindableProperty.CreateAttached("Radius", typeof(CornerRadius), typeof(Corners), new CornerRadius(0),
            propertyChanged: OnRadiusChanged);

    public static CornerRadius GetRadius(BindableObject view) => (CornerRadius)view.GetValue(RadiusProperty);

    public static void SetRadius(BindableObject view, CornerRadius value) => view.SetValue(RadiusProperty, value);

    private static void OnRadiusChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is Border border)
            border.StrokeShape = new RoundRectangle { CornerRadius = (CornerRadius)newValue };
    }
}
