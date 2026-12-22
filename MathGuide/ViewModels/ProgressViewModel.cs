using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Progress;
using MathGuide.Services;

namespace MathGuide.ViewModels;

public partial class ProgressViewModel(ContentService content, ProgressStore progress) : PageViewModel
{
    private const int HistoryLength = 20;

    [ObservableProperty] private bool _hasAnswers;
    [ObservableProperty] private string _answers = "0";
    [ObservableProperty] private string _accuracy = "–";
    [ObservableProperty] private string _streak = "0";
    [ObservableProperty] private string _bestStreak = "0";
    [ObservableProperty] private IReadOnlyList<TopicCard> _weakTopics = [];
    [ObservableProperty] private IReadOnlyList<TopicCard> _topics = [];
    [ObservableProperty] private IReadOnlyList<LinkItem> _history = [];
    [ObservableProperty] private bool _hasWeakTopics;
    [ObservableProperty] private bool _hasHistory;
    [ObservableProperty] private Choice<string>? _language;

    public IReadOnlyList<Choice<string>> Languages { get; } =
        [new(L.Azerbaijani, "Azərbaycan dili"), new(L.Russian, "Русский")];

    protected override async Task OnLoadAsync()
    {
        Language ??= Languages.First(item => item.Value == L.Language);
        await UserSession.InitializeAsync();
        var library = await content.GetLibraryAsync();
        var statistics = ProgressStatistics.Compute(
            await progress.GetAnswersAsync(UserSession.UserId), DateTime.UtcNow, TimeZoneInfo.Local);

        HasAnswers = statistics.TotalAnswers > 0;
        Answers = statistics.TotalAnswers.ToString();
        Accuracy = HasAnswers ? Percent(statistics.Accuracy) : "–";
        Streak = statistics.CurrentStreak.ToString();
        BestStreak = statistics.BestStreak.ToString();
        Topics = statistics.Topics.Select(topic => Card(library, topic)).OfType<TopicCard>().ToList();
        WeakTopics = statistics.WeakTopics.Select(topic => Card(library, topic)).OfType<TopicCard>().ToList();
        HasWeakTopics = WeakTopics.Count > 0;
        History = (await progress.GetAttemptsAsync(UserSession.UserId, HistoryLength)).Select(attempt => new LinkItem(attempt.Id,
            library.FindExam(attempt.ExamId)?.Title.Current ?? library.FindTopic(attempt.TopicId)?.Topic.Title.Current ??
            (attempt.Grade is { } grade ? Texts.Grade(grade) : L.T("Quiz_AllGrades")),
            L.T("Progress_Attempt", attempt.FinishedAtUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                attempt.Score.ToString("0.#", L.Culture), attempt.CorrectCount, attempt.QuestionCount))).ToList();
        HasHistory = History.Count > 0;
    }

    private static string Percent(double share) => $"{Math.Round(share * 100)}%";

    private static TopicCard? Card(ContentLibrary library, TopicAccuracy topic) =>
        library.FindTopic(topic.TopicId) is not { } entry ? null : new TopicCard
        {
            Id = topic.TopicId,
            Title = entry.Topic.Title.Current,
            Section = Texts.Grade(entry.Grade),
            Meta = L.T("Progress_TopicMeta", Percent(topic.Accuracy), topic.Answers),
            Progress = topic.Accuracy
        };

    partial void OnLanguageChanged(Choice<string>? value)
    {
        if (value is null || value.Value == L.Language)
            return;
        AppSettings.Language = value.Value;
        L.SetLanguage(value.Value);
        // Strings are read when a page is created, so build the pages again.
        Application.Current!.Windows[0].Page = new AppShell();
    }

    [RelayCommand]
    private Task OpenTopicAsync(string id) => Nav.TopicAsync(id);

    [RelayCommand]
    private async Task ExportAsync()
    {
        try
        {
            var archive = await progress.ExportAsync(UserSession.UserId, DateTime.UtcNow);
            var path = Path.Combine(FileSystem.CacheDirectory, $"mathguide-{DateTime.Now:yyyy-MM-dd}.json");
            await File.WriteAllTextAsync(path, archive.ToJson());
            await Share.Default.RequestAsync(new ShareFileRequest(L.T("Progress_Export"), new ShareFile(path, "application/json")));
        }
        catch (Exception exception)
        {
            await ShowErrorAsync("Progress_Export", exception);
        }
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        try
        {
            if (await FilePicker.Default.PickAsync() is not { } file)
                return;
            await using var stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream);
            await progress.ImportAsync(UserSession.UserId, ProgressArchive.FromJson(await reader.ReadToEndAsync()));
            await LoadAsync();
            await Shell.Current.DisplayAlert(L.T("Progress_Import"), L.T("Progress_Imported"), L.T("Common_Ok"));
        }
        catch (Exception exception)
        {
            await ShowErrorAsync("Progress_Import", exception);
        }
    }

    [RelayCommand]
    private async Task ClearAsync()
    {
        if (!await Shell.Current.DisplayAlert(L.T("Progress_Clear"), L.T("Progress_ClearConfirm"),
                L.T("Progress_Clear"), L.T("Common_Cancel")))
            return;
        await progress.ClearAsync(UserSession.UserId);
        await LoadAsync();
    }

    private static Task ShowErrorAsync(string titleKey, Exception exception) => Shell.Current.DisplayAlert(
        L.T(titleKey), exception is FormatException ? exception.Message : L.T("Common_Failed"), L.T("Common_Ok"));
}
