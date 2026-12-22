using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Progress;

namespace MathGuide.ViewModels;

/// <summary>Turns content into the cards and captions that several pages share.</summary>
internal static class Texts
{
    public static string Grade(int grade) => L.T("Common_Grade", grade, OrdinalSuffix(grade));

    /// <summary>1-ci, 3-cü, 6-cı, 9-cu: the ending follows the last vowel of the number's name.</summary>
    private static string OrdinalSuffix(int grade) => grade switch { 3 or 4 => "cü", 6 => "cı", 9 or 10 => "cu", _ => "ci" };

    public static string Difficulty(Difficulty difficulty) => L.T($"Difficulty_{difficulty}");

    public static string Type(ProblemType type) => L.T($"Type_{type}");

    public static IReadOnlyList<GradeChip> GradeChips(int selected) =>
        Enumerable.Range(1, 11).Select(grade => new GradeChip(grade, Grade(grade), grade == selected)).ToList();

    public static TopicCard Card(TopicEntry entry, ContentLibrary library, IEnumerable<AnswerRecord> answers)
    {
        var ids = entry.Topic.Problems.Select(problem => problem.Id).ToHashSet();
        var solved = answers.Where(answer => answer.Credit >= 1 && ids.Contains(answer.ProblemId))
            .Select(answer => answer.ProblemId).Distinct().Count();
        return new TopicCard
        {
            Id = entry.Topic.Id,
            Title = entry.Topic.Title.Current,
            Summary = entry.Topic.Summary.Current,
            Section = $"{Grade(entry.Grade)} · {library.FindSection(entry.Topic.Section)?.Title.Current}",
            Meta = L.T("Topic_Solved", solved, ids.Count),
            Progress = ids.Count == 0 ? 0 : (double)solved / ids.Count
        };
    }

    public static LinkItem Link(ProblemEntry entry) => new(entry.Problem.Id, MathText.ToPlain(entry.Problem.Prompt.Current),
        $"{entry.Problem.Id} · {Difficulty(entry.Problem.Difficulty)} · {Type(entry.Problem.Type)}");
}
