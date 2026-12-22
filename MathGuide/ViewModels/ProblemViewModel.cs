using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Practice;
using MathGuide.Progress;
using MathGuide.Rendering;
using MathGuide.Services;

namespace MathGuide.ViewModels;

/// <summary>One problem: try it, take hints one at a time, then see the solution.</summary>
public partial class ProblemViewModel(ContentService content, ProgressStore progress) : PageViewModel, IQueryAttributable
{
    private string _id = "";
    private ProblemEntry? _entry;
    private int _hints;
    private bool _recorded;

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string? _html;
    [ObservableProperty] private string? _feedback;
    [ObservableProperty] private bool _isCorrect;
    [ObservableProperty] private bool _canHint;
    [ObservableProperty] private bool _canCheck;
    [ObservableProperty] private bool _solutionShown;
    [ObservableProperty] private string _hintText = "";
    [ObservableProperty] private string _bookmarkText = "";

    public Problem? Problem => _entry?.Problem;
    public string? Response { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("id", out var id))
            return;
        _id = (string)id;
        SolutionShown = query.TryGetValue("solution", out var shown) && shown is true;
    }

    protected override async Task OnLoadAsync()
    {
        var library = await content.GetLibraryAsync();
        _entry = library.FindProblem(_id) ?? throw new ContentException($"Unknown problem '{_id}'.");
        Title = $"{_entry.Problem.Id} · {Texts.Difficulty(_entry.Problem.Difficulty)}";
        ShowBookmark(await progress.IsBookmarkedAsync(UserSession.UserId, BookmarkKind.Problem, _id));
        Refresh();
        OnPropertyChanged(nameof(Problem));
    }

    [RelayCommand]
    private async Task CheckAsync()
    {
        if (_entry is null || SolutionShown || _entry.Problem.Type == ProblemType.Written)
            return;
        if (string.IsNullOrWhiteSpace(Response))
        {
            (Feedback, IsCorrect) = (L.T("Problem_Empty"), false);
            return;
        }
        if (_entry.Problem.Type == ProblemType.Coded && !AnswerChecker.IsWellFormed(Response))
        {
            (Feedback, IsCorrect) = (L.T("Problem_BadFormat"), false);
            return;
        }

        IsCorrect = AnswerChecker.IsCorrect(_entry.Problem, Response);
        Feedback = L.T(IsCorrect ? "Problem_Correct" : "Problem_Wrong");
        // Only the first try counts, otherwise guessing until it is right would look like mastery.
        if (!_recorded)
        {
            _recorded = true;
            await progress.SaveAnswerAsync(UserSession.UserId, _entry, Response, IsCorrect ? 1 : 0, DateTime.UtcNow);
        }
    }

    [RelayCommand]
    private void ShowHint()
    {
        _hints++;
        Refresh();
    }

    [RelayCommand]
    private void ShowSolution()
    {
        SolutionShown = true;
        Refresh();
        OnPropertyChanged(nameof(Problem));
    }

    [RelayCommand]
    private async Task ToggleBookmarkAsync() =>
        ShowBookmark(await progress.ToggleBookmarkAsync(UserSession.UserId, BookmarkKind.Problem, _id, DateTime.UtcNow));

    private void ShowBookmark(bool isSet) => BookmarkText = L.T(isSet ? "Bookmark_Remove" : "Bookmark_Add");

    private void Refresh()
    {
        if (_entry is null)
            return;
        var problem = _entry.Problem;
        CanHint = !SolutionShown && _hints < problem.Hints.Count;
        CanCheck = !SolutionShown && problem.Type != ProblemType.Written;
        HintText = L.T("Problem_ShowHint", Math.Min(_hints + 1, problem.Hints.Count), problem.Hints.Count);
        Html = MathHtml.Problem(problem, _hints, SolutionShown, problem.Type == ProblemType.Choice ? Response : null);
    }
}
