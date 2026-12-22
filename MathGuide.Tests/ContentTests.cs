using System.Text;
using MathGuide.Content;

namespace MathGuide.Tests;

/// <summary>Run after every content change: dotnet test --filter ContentTests.</summary>
public class ContentTests
{
    private sealed class MemorySource(Dictionary<string, string> files) : IContentSource
    {
        public Task<Stream> OpenAsync(string path, CancellationToken ct = default) =>
            Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(files[path])));
    }

    [Fact]
    public async Task Shipped_content_has_no_mistakes() =>
        Assert.Empty(ContentValidator.Validate(await TestContent.LoadAsync()));

    [Fact]
    public async Task Every_grade_has_topics_with_problems()
    {
        var library = await TestContent.LoadAsync();
        Assert.Equal(Enumerable.Range(1, 11), library.Grades.Select(file => file.Grade));
        Assert.All(library.AllTopics, entry => Assert.NotEmpty(entry.Topic.Problems));
    }

    [Fact]
    public async Task Every_document_and_gradient_exists()
    {
        var library = await TestContent.LoadAsync();
        Assert.All(library.Index.Documents, document => Assert.True(File.Exists(Path.Combine(TestContent.RawFolder, document.File)), document.File));
        Assert.All(library.Index.Documents, document => Assert.Contains(library.AllTopics, entry => entry.Topic.Documents.Contains(document.Id)));
    }

    [Fact]
    public async Task Filters_combine()
    {
        var library = await TestContent.LoadAsync();
        var found = library.GetProblems(new ProblemFilter
        {
            Grade = 8, SectionId = "algebra", Difficulty = Difficulty.Medium, Type = ProblemType.Choice
        });
        Assert.NotEmpty(found);
        Assert.All(found, entry => Assert.Equal(
            (8, "algebra", Difficulty.Medium, ProblemType.Choice),
            (entry.Grade, entry.Topic.Section, entry.Problem.Difficulty, entry.Problem.Type)));
    }

    [Fact]
    public void Verified_filter_hides_drafts()
    {
        var reviewed = new Verification { Status = ReviewStatus.Reviewed, ReviewedBy = "A", ReviewedOn = new DateOnly(2026, 1, 1) };
        var library = TestContent.Library(("t", 5, [TestContent.Choice("a"), TestContent.Choice("b", verification: reviewed)]));
        Assert.Equal("b", Assert.Single(library.GetProblems(new ProblemFilter { VerifiedOnly = true })).Problem.Id);
    }

    [Theory]
    [InlineData("""{"schemaVersion":1,"grade":5,"topics":[],"tpoics":[]}""", "tpoics")]
    [InlineData("""{"schemaVersion":2,"grade":5,"topics":[]}""", "version 2")]
    [InlineData("""{"schemaVersion":1,"grade":5,"topics":[{"id":"a","title":{"ru":"x"}}]}""", "az")]
    [InlineData("not json", "g.json")]
    public async Task Broken_files_name_the_problem(string grade, string expected)
    {
        var source = new MemorySource(new()
        {
            [ContentLoader.IndexPath] = """{"schemaVersion":1,"gradeFiles":["g.json"]}""", ["g.json"] = grade
        });
        var exception = await Assert.ThrowsAsync<ContentException>(() => ContentLoader.LoadAsync(source));
        Assert.Contains(expected, exception.Message);
        Assert.Contains("g.json", exception.Message);
    }

    [Fact]
    public void Validator_reports_unsupported_claims_and_bad_answers()
    {
        var library = TestContent.Library(("t", 5,
        [
            TestContent.Choice("official", verification: new() { Status = ReviewStatus.Official }),
            TestContent.Choice("reviewed", verification: new() { Status = ReviewStatus.Reviewed }),
            TestContent.Choice("option", correct: 3),
            TestContent.Coded("coded", "beş"),
            TestContent.Written("dollar") with { Prompt = new("$x") }
        ]));
        var errors = ContentValidator.Validate(library);
        foreach (var id in new[] { "official", "reviewed", "option", "coded", "dollar" })
            Assert.Single(errors, error => error.StartsWith(id + ":"));
    }

    [Fact]
    public void Duplicate_ids_are_rejected() => Assert.Throws<ContentException>(() =>
        TestContent.Library(("a", 5, [TestContent.Choice("1")]), ("b", 6, [TestContent.Choice("1")])));

    [Theory]
    [InlineData("ucbucaq", "g07-triangles")]
    [InlineData("ÜÇBUCAQLAR", "g07-triangles")]
    [InlineData("viyet", "g08-quadratic-equations")]
    [InlineData("пифагор", "g08-pythagoras")]
    [InlineData("İnteqral", "g11-integral")]
    [InlineData("8-02-1", "8-02-1")]
    public async Task Search_finds(string query, string expected)
    {
        var hits = new ContentSearch(await TestContent.LoadAsync()).Search(query);
        Assert.Contains(hits.Take(3), hit => hit.Id == expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("zzzz")]
    [InlineData(null)]
    public async Task Search_without_matches_is_empty(string? query) =>
        Assert.Empty(new ContentSearch(await TestContent.LoadAsync()).Search(query));

    [Theory]
    [InlineData("Hesabla: $\\frac{3}{4} + \\frac{1}{6}$", "Hesabla: 3/4 + 1/6")]
    [InlineData("$x^2 - 5x + 6 = 0$", "x² - 5x + 6 = 0")]
    [InlineData("$\\frac{x^2 - 4}{x - 2}$", "(x² - 4)/(x - 2)")]
    [InlineData("$\\sqrt{12} \\cdot \\sqrt{27}$", "√12 · √27")]
    [InlineData("$0{,}6$ və $a_{12}$", "0,6 və a₁₂")]
    [InlineData("$\\log_{0{,}5} x$, $\\lim\\limits_{x \\to 1} x$", "log₀,₅ x, lim_(x → 1) x")]
    [InlineData("5 manat", "5 manat")]
    public void Latex_becomes_plain_text(string latex, string plain) => Assert.Equal(plain, MathText.ToPlain(latex));

    [Fact]
    public async Task Prompts_leave_no_latex_in_lists()
    {
        foreach (var entry in (await TestContent.LoadAsync()).AllProblems)
        {
            var plain = MathText.ToPlain(entry.Problem.Prompt.Az);
            Assert.False(plain.IndexOfAny(['\\', '{', '}', '$']) >= 0, $"{entry.Problem.Id}: {plain}");
        }
    }
}
