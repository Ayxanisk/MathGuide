using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Models;
using MathGuide.Progress;
using MathGuide.Services;

namespace MathGuide.ViewModels;

/// <summary>Topics of one section in one grade.</summary>
public partial class RulesListViewModel(ContentService content, ProgressStore progress) : PageViewModel, IQueryAttributable
{
    private int _grade;
    private string _sectionId = "";

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private IReadOnlyList<TopicCard> _topics = [];

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        // Shell calls this again with an empty query when the student comes back.
        if (!query.ContainsKey("grade"))
            return;
        _grade = (int)query["grade"];
        _sectionId = (string)query["section"];
    }

    protected override async Task OnLoadAsync()
    {
        var library = await content.GetLibraryAsync();
        var answers = await progress.GetAnswersAsync(UserSession.UserId);
        Title = $"{library.FindSection(_sectionId)?.Title.Current} · {Texts.Grade(_grade)}";
        Topics = library.GetTopics(_grade, _sectionId).Select(entry => Texts.Card(entry, library, answers)).ToList();
    }

    [RelayCommand]
    private Task OpenTopicAsync(string id) => Nav.TopicAsync(id);
}
