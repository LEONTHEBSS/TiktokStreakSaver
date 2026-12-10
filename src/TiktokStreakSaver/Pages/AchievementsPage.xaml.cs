using TiktokStreakSaver.Services;
using TiktokStreakSaver.Views;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class AchievementsPage : ContentPage
{
    private readonly SettingsService _settingsService = new();

    public AchievementsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        LoadBadges();
        await Motion.StaggerAsync(ContentStack);
    }

    private async void OnStickerStudioClicked(object? sender, EventArgs e)
    {
        var summary = AchievementService.GetSummary(_settingsService);
        await Navigation.PushAsync(new StickerStudioPage(summary.BestStreak));
    }

    private void LoadBadges()
    {
        var summary = AchievementService.GetSummary(_settingsService);
        var achievements = AchievementService.GetAchievements(_settingsService, summary);
        SummaryLabel.Text = $"{achievements.Count(a => a.Unlocked)} of {achievements.Count} unlocked · best streak {summary.BestStreak}";

        BadgeGrid.Children.Clear();
        BadgeGrid.RowDefinitions.Clear();
        for (int i = 0; i < achievements.Count; i++)
        {
            if (i % 2 == 0)
                BadgeGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            BadgeGrid.Add(CreateBadge(achievements[i]), i % 2, i / 2);
        }
    }

    private static View CreateBadge(Achievement achievement)
    {
        var stack = new VerticalStackLayout
        {
            Spacing = 4,
            Opacity = achievement.Unlocked ? 1 : 0.45
        };
        stack.Children.Add(new IconView
        {
            Icon = achievement.Icon,
            Tint = achievement.Unlocked ? ThemeService.Accent : Colors.Gray,
            WidthRequest = 46,
            HeightRequest = 46,
            HorizontalOptions = LayoutOptions.Center
        });
        stack.Children.Add(new Label
        {
            Text = achievement.Title,
            FontFamily = Services.ThemeService.SemiFont,
            FontSize = 15,
            HorizontalTextAlignment = TextAlignment.Center
        });
        stack.Children.Add(new Label
        {
            Text = achievement.Description,
            FontSize = 12,
            Opacity = 0.7,
            HorizontalTextAlignment = TextAlignment.Center
        });
        stack.Children.Add(new Label
        {
            Text = achievement.Unlocked ? "Unlocked" : $"\u200E{achievement.Current} / {achievement.Target}",
            FontFamily = Services.ThemeService.MediumFont,
            FontSize = 12,
            HorizontalOptions = LayoutOptions.Center
        });

        return new Border
        {
            Style = (Style)Application.Current!.Resources[achievement.Unlocked ? "HeroCard" : "SectionCard"],
            Content = stack
        };
    }
}
