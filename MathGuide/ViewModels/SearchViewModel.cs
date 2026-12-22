using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Services;

namespace MathGuide.ViewModels;

public partial class SearchViewModel(ContentService content) : PageViewModel
{
    private ContentSearch? _search;

    [ObservableProperty] private string _query = "";
    [ObservableProperty] private IReadOnlyList<SearchHit> _hits = [];
    [ObservableProperty] private string _emptyText = L.T("Search_Prompt");

    protected override async Task OnLoadAsync()
    {
        _search = await content.GetSearchAsync();
        Update();
    }

    partial void OnQueryChanged(string value) => Update();

    private void Update()
    {
        Hits = _search?.Search(Query) ?? [];
        EmptyText = L.T(string.IsNullOrWhiteSpace(Query) ? "Search_Prompt" : "Search_Nothing");
    }

    [RelayCommand]
    private Task OpenAsync(SearchHit hit) => Nav.HitAsync(hit);
}
