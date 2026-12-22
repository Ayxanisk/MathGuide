using System.Text.RegularExpressions;
using MathGuide.Content;
using MathGuide.Solving;

namespace MathGuide.Practice;

public static partial class AnswerChecker
{
    /// <summary>Marks an examiner can give for a written task.</summary>
    public static readonly IReadOnlyList<double> WrittenMarks = [0, 1.0 / 3, 0.5, 2.0 / 3, 1];

    /// <summary>
    /// Compares numbers by value, so 0,5 = 0.5 = 1/2. Several values are separated by ";" and
    /// may come in any order. "x =" prefixes and units after the number are ignored for degrees and percent.
    /// </summary>
    public static bool IsCorrect(Problem problem, string? response)
    {
        if (string.IsNullOrWhiteSpace(response))
            return false;

        switch (problem.Type)
        {
            case ProblemType.Choice:
                return int.TryParse(response, out var option) && option == problem.CorrectOption;
            case ProblemType.Coded:
                return TryParse(response, out var given) &&
                       problem.Answers.Any(answer => TryParse(answer, out var expected) && given.SequenceEqual(expected));
            default:
                return false;
        }
    }

    /// <summary>Whether the text can be read as an answer at all; used to warn about typing mistakes.</summary>
    public static bool IsWellFormed(string? text) => !string.IsNullOrWhiteSpace(text) && TryParse(text, out _);

    private static bool TryParse(string text, out List<Rational> values)
    {
        values = [];
        foreach (var part in text.Replace('−', '-').Replace('–', '-').Split(';'))
        {
            var number = Decoration().Replace(part.Trim(), "").Replace(" ", "");
            if (!Rational.TryParse(number, out var value))
                return false;
            values.Add(value);
        }
        values.Sort();
        return true;
    }

    [GeneratedRegex(@"^[a-zA-Zа-яА-Я][₁₂\d]?\s*=|[°%]$")]
    private static partial Regex Decoration();
}
