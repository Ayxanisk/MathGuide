using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Practice;
using MathGuide.Progress;
using MathGuide.Rendering;
using MathGuide.Services;

namespace MathGuide.ViewModels;

public partial class TopicViewModel(ContentService content, ProgressStore progress, PdfManagerService pdfs)
    : PageViewModel, IQueryAttributable
{
    private string _id = "";
    private ContentLibrary? _library;
    private TopicEntry? _entry;

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string? _html;
    [ObservableProperty] private bool _hasProblems;
    [ObservableProperty] private bool _hasDocuments;
    [ObservableProperty] private string _bookmarkText = "";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id))
            _id = (string)id;
    }

    protected override async Task OnLoadAsync()
    {
        _library = await content.GetLibraryAsync();
        _entry = _library.FindTopic(_id) ?? throw new ContentException($"Unknown topic '{_id}'.");
        Title = _entry.Topic.Title.Current;
        Html ??= MathHtml.Theory(_entry.Topic);
        HasProblems = _entry.Topic.Problems.Count > 0;
        HasDocuments = _entry.Topic.Documents.Count > 0;
        ShowBookmark(await progress.IsBookmarkedAsync(UserSession.UserId, BookmarkKind.Topic, _id));
        await progress.RecordVisitAsync(UserSession.UserId, _id, DateTime.UtcNow);
    }

    [RelayCommand]
    private async Task ToggleBookmarkAsync() =>
        ShowBookmark(await progress.ToggleBookmarkAsync(UserSession.UserId, BookmarkKind.Topic, _id, DateTime.UtcNow));

    private void ShowBookmark(bool isSet) => BookmarkText = L.T(isSet ? "Bookmark_Remove" : "Bookmark_Add");

    [RelayCommand]
    private Task OpenProblemsAsync() => Nav.ProblemsAsync(_id);

    [RelayCommand]
    private Task PractiseAsync() => _library is null || _entry is null
        ? Task.CompletedTask
        : Nav.QuizAsync(new QuizBuilder(_library).BuildPractice(
            new ProblemFilter { Grade = _entry.Grade, TopicId = _id }, _entry.Topic.Problems.Count));

    [RelayCommand]
    private async Task OpenPdfAsync()
    {
        var documents = _entry?.Topic.Documents.Select(id => _library!.FindDocument(id)).OfType<ReferenceDocument>().ToList();
        if (documents is not { Count: > 0 })
            return;

        var titles = documents.ToDictionary(item => $"{item.Title.Current} ({item.Language.ToUpperInvariant()})");
        var choice = titles.Count == 1
            ? titles.Keys.First()
            : await Shell.Current.DisplayActionSheet(L.T("Topic_Pdf"), L.T("Common_Cancel"), null, [.. titles.Keys]);
        if (choice is null || !titles.TryGetValue(choice, out var document))
            return;

        try
        {
            var path = await pdfs.GetPdfFilePathAsync(document.File);
            if (!await Launcher.Default.OpenAsync(new OpenFileRequest(document.Title.Current, new ReadOnlyFile(path, "application/pdf"))))
                await Shell.Current.DisplayAlert(L.T("Pdf_Failed"), L.T("Pdf_NoApp"), L.T("Common_Ok"));
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            await Shell.Current.DisplayAlert(L.T("Pdf_Failed"), L.T("Pdf_NoApp"), L.T("Common_Ok"));
        }
    }
}
