using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Rendering;

namespace MathGuide.Tests;

public class PresentationTests
{
    private static Dictionary<string, string> Strings(string culture)
    {
        var resources = new ResourceManager("MathGuide.Localization.AppStrings", typeof(L).Assembly);
        var set = resources.GetResourceSet(culture == "" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(culture), true, false)!;
        return set.Cast<DictionaryEntry>().ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);
    }

    [Fact]
    public void Languages_have_the_same_keys_and_no_unknown_placeholders()
    {
        var az = Strings("");
        var ru = Strings("ru");
        Assert.Equal(az.Keys.Order(), ru.Keys.Order());
        Assert.All(az, entry => Assert.Subset(Placeholders(entry.Value), Placeholders(ru[entry.Key])));

        static HashSet<string> Placeholders(string text) =>
            Regex.Matches(text, @"\{\d\}").Select(match => match.Value).ToHashSet();
    }

    [Fact]
    public void Text_is_escaped()
    {
        var html = MathHtml.Problem(TestContent.Written("a") with { Prompt = new("<script>alert(1)</script> $a < b$") });
        Assert.DoesNotContain("<script>alert", html);
        Assert.Contains("$a &lt; b$", html);
    }

    [Fact]
    public async Task Solution_stays_hidden_until_asked_for()
    {
        var problem = (await TestContent.LoadAsync()).FindProblem("8-02-2")!.Problem;

        var question = MathHtml.Problem(problem);
        Assert.DoesNotContain("class=\"steps\"", question);
        Assert.DoesNotContain("class=\"right\"", question);
        Assert.DoesNotContain(L.T("Problem_HintN", 1), question);

        Assert.Contains(L.T("Problem_HintN", 1), MathHtml.Problem(problem, hints: 1));

        var solution = MathHtml.Problem(problem, showSolution: true);
        Assert.Contains("class=\"steps\"", solution);
        Assert.Contains("class=\"right\"", solution);
    }

    [Fact]
    public async Task Drafts_are_labelled()
    {
        var library = await TestContent.LoadAsync();
        Assert.All(library.AllProblems.Where(entry => !entry.Problem.Verification.IsVerified),
            entry => Assert.Contains(L.T("Status_Draft"), MathHtml.Problem(entry.Problem)));
        var reviewed = new Verification { Status = ReviewStatus.Reviewed, ReviewedBy = "A. Müəllim", ReviewedOn = new DateOnly(2026, 9, 1) };
        var html = MathHtml.Problem(TestContent.Choice("a", verification: reviewed));
        Assert.DoesNotContain(L.T("Status_Draft"), html);
        Assert.Contains("01.09.2026", html);
    }
}
