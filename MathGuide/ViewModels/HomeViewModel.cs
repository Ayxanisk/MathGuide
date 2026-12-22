using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Progress;
using MathGuide.Services;

namespace MathGuide.ViewModels;

public partial class HomeViewModel(ContentService content, ProgressStore progress) : PageViewModel
{
    private const int CardCount = 4;

    [ObservableProperty] private string _greeting = L.T("Home_Hello");
    [ObservableProperty] private string _streakText = "";
    [ObservableProperty] private int _points;
    [ObservableProperty] private double _goalProgress;
    [ObservableProperty] private string _goalText = "";
    [ObservableProperty] private string _cardsTitle = "";
    [ObservableProperty] private IReadOnlyList<TopicCard> _cards = [];
    [ObservableProperty] private IReadOnlyList<GradeChip> _grades = [];

    protected override async Task OnLoadAsync()
    {
        await UserSession.InitializeAsync();
        var library = await content.GetLibraryAsync();
        var answers = await progress.GetAnswersAsync(UserSession.UserId);
        var statistics = ProgressStatistics.Compute(answers, DateTime.UtcNow, TimeZoneInfo.Local);

        Greeting = UserSession.IsAuthenticated ? L.T("Home_HelloName", UserSession.Name) : L.T("Home_Hello");
        StreakText = statistics.CurrentStreak > 0 ? L.T("Home_Streak", statistics.CurrentStreak) : L.T("Home_NoStreak");
        Points = statistics.WeeklyPoints;
        GoalProgress = Math.Min(1, (double)Points / ProgressStatistics.WeeklyGoal);
        GoalText = Points >= ProgressStatistics.WeeklyGoal
            ? L.T("Home_GoalDone")
            : L.T("Home_Goal", ProgressStatistics.WeeklyGoal - Points, ProgressStatistics.WeeklyGoal);
        Grades = Texts.GradeChips(AppSettings.Grade);

        var recent = (await progress.GetRecentTopicsAsync(UserSession.UserId, CardCount))
            .Select(visit => library.FindTopic(visit.TopicId)).OfType<Content.TopicEntry>().ToList();
        CardsTitle = L.T(recent.Count > 0 ? "Home_Continue" : "Home_Start");
        if (recent.Count == 0)
            recent = library.GetTopics(AppSettings.Grade).Take(CardCount).ToList();
        Cards = recent.Select(entry => Texts.Card(entry, library, answers)).ToList();
    }

    [RelayCommand]
    private Task OpenTopicAsync(string id) => Nav.TopicAsync(id);

    [RelayCommand]
    private Task OpenGradeAsync(int grade)
    {
        AppSettings.Grade = grade;
        return Nav.TabAsync("rules");
    }

    [RelayCommand]
    private Task PractiseAsync() => Nav.TabAsync("tests");
}
