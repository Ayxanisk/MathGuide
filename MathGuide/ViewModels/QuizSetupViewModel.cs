using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Practice;
using MathGuide.Services;

namespace MathGuide.ViewModels;

public sealed record ExamCard(string Id, string Title, string Description);

public partial class QuizSetupViewModel(ContentService content) : PageViewModel
{
    private ContentLibrary? _library;

    [ObservableProperty] private IReadOnlyList<Choice<string?>> _topics = [];
    [ObservableProperty] private Choice<int?>? _grade;
    [ObservableProperty] private Choice<string?>? _topic;
    [ObservableProperty] private Choice<Difficulty?>? _difficulty;
    [ObservableProperty] private Choice<int>? _count;
    [ObservableProperty] private bool _verifiedOnly;
    [ObservableProperty] private string _available = "";
    [ObservableProperty] private bool _canStart;
    [ObservableProperty] private IReadOnlyList<ExamCard> _exams = [];

    public IReadOnlyList<Choice<int?>> Grades { get; } =
        [new(null, L.T("Quiz_AllGrades")), .. Enumerable.Range(1, 11).Select(grade => new Choice<int?>(grade, Texts.Grade(grade)))];

    public IReadOnlyList<Choice<Difficulty?>> Difficulties { get; } = CreateDifficulties();

    public IReadOnlyList<Choice<int>> Counts { get; } = new[] { 5, 10, 15, 20, 30 }
        .Select(count => new Choice<int>(count, count.ToString())).ToList();

    internal static IReadOnlyList<Choice<Difficulty?>> CreateDifficulties() =>
        [new(null, L.T("Quiz_AnyDifficulty")), .. Enum.GetValues<Difficulty>().Select(value => new Choice<Difficulty?>(value, Texts.Difficulty(value)))];

    protected override async Task OnLoadAsync()
    {
        _library = await content.GetLibraryAsync();
        VerifiedOnly = AppSettings.VerifiedOnly;
        Difficulty ??= Difficulties[0];
        Count ??= Counts[1];
        if (Grade is null)
            Grade = Grades[AppSettings.Grade];
        else
            ShowAvailable();
        Exams = _library.Index.Exams.Select(exam => new ExamCard(exam.Id, exam.Title.Current,
            L.T("Quiz_ExamFormat", exam.Choice, exam.Coded, exam.Written, exam.SuggestedMinutes) +
            (exam.WrongChoicePenalty > 0 ? " " + L.T("Quiz_ExamPenalty") : ""))).ToList();
    }

    partial void OnGradeChanged(Choice<int?>? value)
    {
        List<Choice<string?>> topics = [new(null, L.T("Quiz_AllTopics"))];
        if (value?.Value is { } grade && _library is not null)
            topics.AddRange(_library.GetTopics(grade).Select(entry => new Choice<string?>(entry.Topic.Id, entry.Topic.Title.Current)));
        Topics = topics;
        Topic = topics[0];
        ShowAvailable();
    }

    partial void OnTopicChanged(Choice<string?>? value) => ShowAvailable();
    partial void OnDifficultyChanged(Choice<Difficulty?>? value) => ShowAvailable();

    partial void OnVerifiedOnlyChanged(bool value)
    {
        AppSettings.VerifiedOnly = value;
        ShowAvailable();
    }

    private ProblemFilter Filter => new()
    {
        Grade = Grade?.Value, TopicId = Topic?.Value, Difficulty = Difficulty?.Value, VerifiedOnly = VerifiedOnly
    };

    private void ShowAvailable()
    {
        var found = _library?.GetProblems(Filter).Count ?? 0;
        CanStart = found > 0;
        Available = L.T(found > 0 ? "Quiz_Available" : "Quiz_NoneAvailable", found);
    }

    [RelayCommand]
    private async Task StartPracticeAsync()
    {
        if (_library is not null && CanStart)
            await Nav.QuizAsync(new QuizBuilder(_library).BuildPractice(Filter, Count?.Value ?? 10));
    }

    [RelayCommand]
    private async Task StartExamAsync(string id)
    {
        if (_library?.FindExam(id) is not { } exam)
            return;

        var quiz = new QuizBuilder(_library).BuildExam(exam, VerifiedOnly);
        if (quiz.Questions.Count == 0)
        {
            await Shell.Current.DisplayAlert(exam.Title.Current, L.T("Quiz_NoneAvailable"), L.T("Common_Ok"));
            return;
        }

        var notes = new List<string>();
        if (quiz.Missing > 0)
            notes.Add(L.T("Quiz_Missing", quiz.Missing));
        if (quiz.Drafts > 0)
            notes.Add(L.T("Quiz_Drafts", quiz.Drafts, quiz.Questions.Count));
        notes.Add(L.T("Quiz_NotOfficial"));
        if (await Shell.Current.DisplayAlert(exam.Title.Current, string.Join("\n\n", notes), L.T("Quiz_Start"), L.T("Common_Cancel")))
            await Nav.QuizAsync(quiz);
    }
}
