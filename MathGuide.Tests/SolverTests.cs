using MathGuide.Models;
using MathGuide.Solving;

namespace MathGuide.Tests;

public class SolverTests
{
    [Theory]
    [InlineData("2 + 2 * 2", "6")]
    [InlineData("0,1 + 0,2", "0,3")]
    [InlineData("10 : 4", "2,5")]
    [InlineData("1/3 + 1/3", "2/3 ≈ 0,6667")]
    [InlineData("-2^2", "-4")]
    [InlineData("(-2)²", "4")]
    [InlineData("2(3 + 4)", "14")]
    [InlineData("12 × 3 =", "36")]
    [InlineData("3x4 = ?", "12")]
    [InlineData("7 − 10", "-3")]
    [InlineData("0,05 · 2", "0,1")]
    [InlineData("2x + 3x - 1", "5x - 1")]
    public void Expressions(string input, string answer) => Assert.Equal(answer, MathSolver.Solve(input).Answer);

    [Theory]
    [InlineData("5x − 8 = 2x + 4", "x = 4")]
    [InlineData("3x = 1", "x = 1/3 ≈ 0,3333")]
    [InlineData("x + 2 = 2", "x = 0")]
    [InlineData("х/2 = 5", "x = 10")] // Cyrillic х
    [InlineData("x² - 5x + 6 = 0", "x₁ = 2, x₂ = 3")]
    [InlineData("-x^2 + 4 = 0", "x₁ = -2, x₂ = 2")]
    [InlineData("x^2 - 6x + 9 = 0", "x = 3")]
    [InlineData("x^2 = 2", "x₁ ≈ -1,4142, x₂ ≈ 1,4142")]
    [InlineData("(x-1)(x+2) = 0", "x₁ = -2, x₂ = 1")]
    [InlineData("x^3 + x = x^3 + 5", "x = 5")]
    [InlineData("x^2 + 1 = 0", "Həqiqi kök yoxdur")]
    [InlineData("5x = 5x + 1", "Həlli yoxdur")] // Used to answer "infinitely many".
    [InlineData("2(x + 1) = 2x + 2", "Sonsuz sayda həll var")]
    public void Equations(string input, string answer) => Assert.Equal(answer, MathSolver.Solve(input).Answer);

    [Theory]
    [InlineData("", "Solver_Empty")]
    [InlineData("=", "Solver_Empty")]
    [InlineData("5 : 0", "Solver_DivideByZero")]
    [InlineData("1 : (2 - 2)", "Solver_DivideByZero")]
    [InlineData("1 : x = 2", "Solver_DivideByX")]
    [InlineData("(2 + 3", "Solver_Brackets")]
    [InlineData("2 + 3)", "Solver_Brackets")]
    [InlineData("2 +", "Solver_Syntax")]
    [InlineData("1.2.3", "Solver_Syntax")]
    [InlineData("x = 1 = 2", "Solver_Syntax")]
    [InlineData("sin 30 + 2", "Solver_UnknownSymbol")]
    [InlineData("x^2 · x^2 = 1", "Solver_Degree")] // Used to lose the x⁴ term.
    [InlineData("0^0", "Solver_ZeroPowerZero")]
    [InlineData("9^999999999999", "Solver_TooComplex")]
    [InlineData("((((9^50)^50)^50)^50)^50", "Solver_TooComplex")]
    public void Bad_input_is_explained(string input, string key) =>
        Assert.Equal(key, Assert.Throws<MathInputException>(() => MathSolver.Solve(input)).Key);

    [Fact]
    public void Steps_show_each_operation() =>
        Assert.Equal(["2 · 3 = 6", "1 + 6 = 7"], MathSolver.Solve("1 + 2 * 3").Steps.Skip(1));

    private sealed class Assistant(SolutionResult? answer) : ISolutionAssistant
    {
        public Task<SolutionResult?> SolveAsync(string question, CancellationToken ct = default) => Task.FromResult(answer);
    }

    [Fact]
    public async Task Lookup_says_where_the_answer_came_from()
    {
        var library = await TestContent.LoadAsync();
        var lookup = new SolutionLookup(library, new Assistant(new SolutionResult { Answer = "?" }));

        Assert.Equal(SolutionOrigin.DraftBank, (await lookup.FindAsync(" 8-02-1 ")).Origin);
        var prompt = library.FindProblem("7-02-2")!.Problem.Prompt.Az;
        Assert.Equal("7-02-2", (await lookup.FindAsync(prompt)).Problem?.Problem.Id);
        Assert.Equal(SolutionOrigin.Computed, (await lookup.FindAsync("2 + 2")).Origin);
        Assert.Equal(SolutionOrigin.AiUnverified, (await lookup.FindAsync("sin 30")).Origin);
    }

    [Fact]
    public async Task Without_an_assistant_the_question_is_refused()
    {
        var library = await TestContent.LoadAsync();
        await Assert.ThrowsAsync<MathInputException>(() => new SolutionLookup(library).FindAsync("sin 30"));
        await Assert.ThrowsAsync<MathInputException>(() => new SolutionLookup(library, new Assistant(null)).FindAsync("sin 30"));
    }
}
