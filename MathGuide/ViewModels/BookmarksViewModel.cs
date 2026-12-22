using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Models;
using MathGuide.Progress;
using MathGuide.Services;

namespace MathGuide.ViewModels;

public partial class BookmarksViewModel(ContentService content, ProgressStore progress) : PageViewModel
{
    [ObservableProperty] private IReadOnlyList<LinkItem> _items = [];

    protected override async Task OnLoadAsync()
    {
        var library = await content.GetLibraryAsync();
        var items = new List<LinkItem>();
        foreach (var bookmark in await progress.GetBookmarksAsync(UserSession.UserId))
        {
            // Content removed by an update is skipped; the bookmark returns if the content does.
            if (bookmark.Kind == BookmarkKind.Topic && library.FindTopic(bookmark.TargetId) is { } topic)
                items.Add(new LinkItem(topic.Topic.Id, topic.Topic.Title.Current, Texts.Grade(topic.Grade), IsTopic: true));
            else if (bookmark.Kind == BookmarkKind.Problem && library.FindProblem(bookmark.TargetId) is { } problem)
                items.Add(Texts.Link(problem));
        }
        Items = items;
    }

    [RelayCommand]
    private Task OpenAsync(LinkItem item) => item.IsTopic ? Nav.TopicAsync(item.Id) : Nav.ProblemAsync(item.Id);
}
