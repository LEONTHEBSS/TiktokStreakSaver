using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views.Personalize;

/// <summary>
/// Profile card with avatar, name and subtitle, laid out according to the selected design.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class ProfileCardView : ContentView
{
    public static readonly BindableProperty DisplayNameProperty =
        BindableProperty.Create(nameof(DisplayName), typeof(string), typeof(ProfileCardView), string.Empty,
            propertyChanged: (bindable, _, _) => ((ProfileCardView)bindable).UpdateText());

    public static readonly BindableProperty SubtitleProperty =
        BindableProperty.Create(nameof(Subtitle), typeof(string), typeof(ProfileCardView), string.Empty,
            propertyChanged: (bindable, _, _) => ((ProfileCardView)bindable).UpdateText());

    public static readonly BindableProperty PhotoSourceProperty =
        BindableProperty.Create(nameof(PhotoSource), typeof(ImageSource), typeof(ProfileCardView), null,
            propertyChanged: (bindable, _, value) => ((ProfileCardView)bindable)._avatar.Source = (ImageSource?)value);

    private readonly AvatarView _avatar = new();
    private readonly Label _name = new() { FontFamily = Services.ThemeService.BoldFont };
    private readonly Label _subtitle = new() { FontSize = 13 };
    private readonly VerticalStackLayout _text;
    private CardDesign? _built;

    public ProfileCardView()
    {
        _text = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        _text.Children.Add(_name);
        _text.Children.Add(_subtitle);
        _name.SetDynamicResource(Label.TextColorProperty, "TextPrimary");
        _subtitle.SetDynamicResource(Label.TextColorProperty, "TextSecondary");

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => AvatarTapped?.Invoke(this, EventArgs.Empty);
        _avatar.GestureRecognizers.Add(tap);
        SemanticProperties.SetDescription(_avatar, "Profile photo");

        UpdateText();
        Build();
        _ = new ViewLifetime(this, Build);
    }

    public string DisplayName
    {
        get => (string)GetValue(DisplayNameProperty);
        set => SetValue(DisplayNameProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public ImageSource? PhotoSource
    {
        get => (ImageSource?)GetValue(PhotoSourceProperty);
        set => SetValue(PhotoSourceProperty, value);
    }

    public event EventHandler? AvatarTapped;

    private void UpdateText()
    {
        _name.Text = string.IsNullOrWhiteSpace(DisplayName) ? "Your name" : DisplayName;
        _subtitle.Text = Subtitle;
        _subtitle.IsVisible = !string.IsNullOrEmpty(Subtitle);
    }

    private void Build()
    {
        var design = ThemeService.ProfileCard;
        if (design == _built) return;
        _built = design;

        // The avatar and text are reused, so release them from the previous layout first.
        (_avatar.Parent as Layout)?.Children.Remove(_avatar);
        (_text.Parent as Layout)?.Children.Remove(_text);

        var card = new Border { StrokeThickness = 1.5 };
        card.SetDynamicResource(Border.StrokeProperty, "HeroStrokeBrush");
        card.SetDynamicResource(VisualElement.BackgroundColorProperty, "Surface");
        card.SetDynamicResource(Personalize.Corners.RadiusProperty, "RadiusCard");

        var centered = design == CardDesign.Banner;
        _text.HorizontalOptions = centered ? LayoutOptions.Center : LayoutOptions.Start;
        _name.HorizontalTextAlignment = _subtitle.HorizontalTextAlignment =
            centered ? TextAlignment.Center : TextAlignment.Start;
        _name.FontSize = design == CardDesign.Compact ? 16 : 22;
        _avatar.Size = design switch { CardDesign.Banner => 120, CardDesign.Compact => 64, _ => 96 };

        if (design == CardDesign.Banner)
        {
            var banner = new BoxView { HeightRequest = 88, VerticalOptions = LayoutOptions.Start };
            banner.SetDynamicResource(VisualElement.BackgroundProperty, "BrandGradientBrush");
            _avatar.HorizontalOptions = LayoutOptions.Center;
            card.Padding = 0;
            card.Content = new Grid
            {
                Children =
                {
                    banner,
                    new VerticalStackLayout
                    {
                        Spacing = 10,
                        Padding = new Thickness(18, 28, 18, 18),
                        Children = { _avatar, _text }
                    }
                }
            };
        }
        else
        {
            card.Padding = design == CardDesign.Compact ? new Thickness(12) : new Thickness(18);
            var row = new Grid
            {
                ColumnSpacing = 16,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star)
                }
            };
            row.Add(_avatar, 0);
            row.Add(_text, 1);
            card.Content = row;
        }

        Content = card;
    }
}
