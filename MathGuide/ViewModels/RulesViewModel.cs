using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Services;

namespace MathGuide.ViewModels;

public partial class RulesViewModel(ContentService content) : PageViewModel
{
    [ObservableProperty] private IReadOnlyList<GradeChip> _grades = [];
    [ObservableProperty] private IReadOnlyList<MathSection> _sections = [];

    protected override async Task OnLoadAsync()
    {
        var library = await content.GetLibraryAsync();
        var grade = AppSettings.Grade;
        Grades = Texts.GradeChips(grade);

        var cards = new List<MathSection>();
        foreach (var section in library.Index.Sections)
        {
            var topics = library.GetTopics(grade, section.Id);
            if (topics.Count == 0)
                continue;

            var odd = cards.Count % 2 == 1;
            cards.Add(new MathSection
            {
                Id = section.Id,
                Title = section.Title.Current,
                Subtitle = L.T("Rules_Counts", topics.Count, topics.Sum(entry => entry.Topic.Problems.Count)),
                Background = (Brush)Application.Current!.Resources[section.Gradient],
                Offset = new Thickness(odd ? 36 : 0, cards.Count == 0 ? 0 : -14, odd ? 0 : 44, 0)
            });
        }
        Sections = cards;
    }

    [RelayCommand]
    private Task SelectGradeAsync(int grade)
    {
        AppSettings.Grade = grade;
        return LoadAsync();
    }

    [RelayCommand]
    private Task OpenSectionAsync(string id) => Nav.TopicsAsync(AppSettings.Grade, id);
}
