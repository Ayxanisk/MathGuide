using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Practice;
using MathGuide.Services;

namespace MathGuide.ViewModels;

public partial class QuizResultViewModel : ObservableObject, IQueryAttributable
{
    [ObservableProperty] private string _score = "";
    [ObservableProperty] private double _scoreShare;
    [ObservableProperty] private string _summary = "";
    [ObservableProperty] private string _note = "";
    [ObservableProperty] private IReadOnlyList<LinkItem> _questions = [];

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("session", out var value) || value is not QuizSession session)
            return;
        var result = session.GetScore();
        Score = result.Score.ToString("0.#", L.Culture);
        ScoreShare = result.Score / 100;
        Summary = L.T("Result_Summary", result.Correct, result.Wrong, result.Skipped, result.Total);
        Note = session.Quiz.Exam is null ? "" : L.T("Result_ExamNote");
        Questions = session.Questions.Select((question, index) => new LinkItem(question.Problem.Id,
            $"{index + 1}. {MathText.ToPlain(question.Problem.Prompt.Current)}", Status(question))).ToList();
    }

    private static string Status(QuestionState question) => L.T(
        !question.IsAnswered ? "Result_Skipped"
        : question.Credit >= 1 ? "Result_Correct"
        : question.Credit > 0 ? "Result_Partly"
        : "Result_Wrong");

    [RelayCommand]
    private Task OpenAsync(string id) => Nav.ProblemAsync(id, showSolution: true);

    [RelayCommand]
    private Task DoneAsync() => Nav.BackAsync();
}
