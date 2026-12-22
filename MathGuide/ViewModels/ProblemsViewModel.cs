using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Services;

namespace MathGuide.ViewModels;

/// <summary>Problems of one topic, optionally of one difficulty.</summary>
public partial class ProblemsViewModel(ContentService content) : PageViewModel, IQueryAttributable
{
    private string _topicId = "";

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private IReadOnlyList<LinkItem> _problems = [];
    [ObservableProperty] private Choice<Difficulty?>? _difficulty;

    public IReadOnlyList<Choice<Difficulty?>> Difficulties { get; } = QuizSetupViewModel.CreateDifficulties();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id))
            _topicId = (string)id;
    }

    protected override async Task OnLoadAsync()
    {
        Difficulty ??= Difficulties[0];
        var library = await content.GetLibraryAsync();
        Title = library.FindTopic(_topicId)?.Topic.Title.Current ?? L.T("Topic_Problems");
        Problems = library.GetProblems(new ProblemFilter { TopicId = _topicId, Difficulty = Difficulty.Value })
            .Select(Texts.Link).ToList();
    }

    async partial void OnDifficultyChanged(Choice<Difficulty?>? value) => await LoadAsync();

    [RelayCommand]
    private Task OpenAsync(string id) => Nav.ProblemAsync(id);
}
