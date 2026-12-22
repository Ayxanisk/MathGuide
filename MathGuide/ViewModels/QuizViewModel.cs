using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Practice;
using MathGuide.Progress;
using MathGuide.Rendering;
using MathGuide.Services;

namespace MathGuide.ViewModels;

/// <summary>
/// Runs a quiz. Practice shows the solution after each answer. An exam shows nothing until the
/// end, when the student marks the written tasks against our solutions.
/// </summary>
public partial class QuizViewModel(ProgressStore progress) : ObservableObject, IQueryAttributable
{
    private int _index;
    private bool _finishing;

    [ObservableProperty] private string _position = "";
    [ObservableProperty] private double _completion;
    [ObservableProperty] private string? _html;
    [ObservableProperty] private string? _feedback;
    [ObservableProperty] private bool _isCorrect;
    [ObservableProperty] private bool _isMarking;
    [ObservableProperty] private bool _canGoBack;
    [ObservableProperty] private string _nextText = "";
    [ObservableProperty] private string? _timeLeft;

    public QuizSession? Session { get; private set; }
    public QuestionState? Question => Session?.Questions[_index];
    public bool IsExam => Session?.Quiz.Mode == QuizMode.Exam;
    /// <summary>All answers are in; only written tasks remain to be marked.</summary>
    public bool IsClosed { get; private set; }

    public IReadOnlyList<MarkChoice> Marks { get; } =
        AnswerChecker.WrittenMarks.Zip(new[] { "0", "1/3", "1/2", "2/3", "1" }, (value, title) => new MarkChoice(value, title)).ToList();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (Session is not null || !query.TryGetValue("quiz", out var quiz))
            return;
        Session = new QuizSession((Quiz)quiz, DateTime.UtcNow);
        Show(0);
    }

    public void Answer(string? response)
    {
        Session?.Answer(_index, response);
        Feedback = null;
        UpdateNextText();
    }

    [RelayCommand]
    private void Back() => Show(Math.Max(0, _index - 1));

    [RelayCommand]
    private async Task NextAsync()
    {
        if (Session is null || Question is not { } question || _finishing)
            return;

        if (IsMarking)
            return; // A mark button moves on.

        if (question.Problem.Type == ProblemType.Coded && question is { IsAnswered: true, IsChecked: false } &&
            !AnswerChecker.IsWellFormed(question.Response))
        {
            (Feedback, IsCorrect) = (L.T("Problem_BadFormat"), false);
            return;
        }

        if (!IsExam && question is { IsAnswered: true, IsChecked: false })
        {
            Session.Check(_index);
            Show(_index);
            return;
        }

        if (_index < Session.Questions.Count - 1)
            Show(_index + 1);
        else if (await ConfirmFinishAsync())
            await FinishAsync();
    }

    [RelayCommand]
    private async Task MarkAsync(double credit)
    {
        if (Session is null || !IsMarking || _finishing)
            return;
        Session.Mark(_index, credit);
        if (!IsClosed && _index < Session.Questions.Count - 1)
            Show(_index + 1);
        else
            await FinishAsync();
    }

    public async Task TickAsync()
    {
        if (Session?.DeadlineUtc is not { } deadline || IsClosed)
            return;
        var left = deadline - DateTime.UtcNow;
        TimeLeft = left > TimeSpan.Zero ? $"{(int)left.TotalMinutes}:{left.Seconds:00}" : "0:00";
        if (left <= TimeSpan.Zero && !_finishing)
        {
            IsClosed = true;
            await Shell.Current.DisplayAlert(L.T("Quiz_TimeUp"), L.T("Quiz_TimeUpText"), L.T("Common_Ok"));
            await FinishAsync();
        }
    }

    private async Task<bool> ConfirmFinishAsync()
    {
        var skipped = Session!.Questions.Count(question => !question.IsAnswered);
        return skipped == 0 || await Shell.Current.DisplayAlert(L.T("Quiz_Finish"), L.T("Quiz_Skipped", skipped),
            L.T("Quiz_Finish"), L.T("Common_Cancel"));
    }

    private async Task FinishAsync()
    {
        IsClosed = true;
        if (Session!.ToMark.FirstOrDefault() is { } unmarked)
        {
            Show(Session.Questions.ToList().IndexOf(unmarked));
            return;
        }

        _finishing = true;
        try
        {
            await progress.SaveQuizAsync(UserSession.UserId, Session, DateTime.UtcNow);
        }
        catch (Exception exception)
        {
            // The result is still worth showing when the disk is full.
            System.Diagnostics.Debug.WriteLine(exception);
            await Shell.Current.DisplayAlert(L.T("Quiz_Finish"), L.T("Quiz_SaveFailed"), L.T("Common_Ok"));
        }
        await Nav.ResultAsync(Session);
    }

    private void Show(int index)
    {
        _index = index;
        var question = Question!;
        var total = Session!.Questions.Count;
        IsMarking = question.NeedsMark && (IsClosed || question.IsChecked);
        var revealed = question.IsChecked || IsMarking;

        Position = L.T("Quiz_Position", index + 1, total);
        Completion = (index + 1.0) / total;
        CanGoBack = index > 0 && !IsClosed && !IsMarking;
        Html = MathHtml.Problem(question.Problem, showSolution: revealed,
            response: question.Problem.Type == ProblemType.Choice ? question.Response : null);
        (Feedback, IsCorrect) = question.IsChecked && question.Credit is { } credit
            ? (L.T(credit >= 1 ? "Problem_Correct" : credit > 0 ? "Problem_Partly" : "Problem_Wrong"), credit >= 1)
            : (null, false);
        UpdateNextText();
        OnPropertyChanged(nameof(Question));
    }

    private void UpdateNextText()
    {
        if (Session is null || Question is not { } question)
            return;
        NextText = L.T(!IsExam && question is { IsAnswered: true, IsChecked: false } ? "Problem_Check"
            : _index == Session.Questions.Count - 1 ? "Quiz_Finish"
            : question.IsAnswered ? "Quiz_Next" : "Quiz_Skip");
    }
}
