using MathGuide.Content;
using MathGuide.Models;

namespace MathGuide.Solving;

/// <summary>Where a solution came from. Screens must show this next to the answer.</summary>
public enum SolutionOrigin
{
    /// <summary>From the problem bank, checked by a named reviewer or taken from an official source.</summary>
    VerifiedBank,
    /// <summary>From the problem bank, not checked by a teacher yet.</summary>
    DraftBank,
    /// <summary>Calculated on the device by <see cref="MathSolver"/>.</summary>
    Computed,
    /// <summary>Written by an AI service. Never stored in the bank or counted as verified.</summary>
    AiUnverified
}

public sealed record LookupResult(SolutionOrigin Origin, ProblemEntry? Problem = null, SolutionResult? Solution = null);

/// <summary>
/// Optional online helper for questions that are not in the bank. The app ships without one;
/// register an implementation in MauiProgram to turn it on. Do not put an API key in the app:
/// call your own server.
/// </summary>
public interface ISolutionAssistant
{
    Task<SolutionResult?> SolveAsync(string question, CancellationToken ct = default);
}

public sealed class SolutionLookup(ContentLibrary library, ISolutionAssistant? assistant = null)
{
    public bool HasAssistant => assistant is not null;

    /// <summary>Tries the bank (by problem code or exact text), then the solver, then the assistant.</summary>
    public async Task<LookupResult> FindAsync(string question, CancellationToken ct = default)
    {
        if (FindInBank(question) is { } entry)
            return new LookupResult(
                entry.Problem.Verification.IsVerified ? SolutionOrigin.VerifiedBank : SolutionOrigin.DraftBank, entry);

        try
        {
            return new LookupResult(SolutionOrigin.Computed, Solution: MathSolver.Solve(question));
        }
        catch (MathInputException) when (assistant is not null)
        {
            if (await assistant.SolveAsync(question, ct) is { } solution)
                return new LookupResult(SolutionOrigin.AiUnverified, Solution: solution);
            throw;
        }
    }

    private ProblemEntry? FindInBank(string question)
    {
        if (library.FindProblem(question) is { } byCode)
            return byCode;
        var key = Key(question);
        return key.Length < 12 ? null : library.AllProblems.FirstOrDefault(entry =>
            Key(entry.Problem.Prompt.Az) == key || (entry.Problem.Prompt.Ru is { } ru && Key(ru) == key));
    }

    private static string Key(string text) =>
        string.Concat(ContentSearch.Fold(MathText.ToPlain(text)).Where(c => !char.IsWhiteSpace(c)));
}
