using System.Numerics;
using System.Text.RegularExpressions;
using MathGuide.Localization;
using MathGuide.Models;

namespace MathGuide.Solving;

/// <summary>Solves arithmetic, linear and quadratic equations exactly and explains each step.</summary>
public static partial class MathSolver
{
    private const int MaxLength = 200;

    public static SolutionResult Solve(string input)
    {
        var expression = Normalize(input);
        var sides = expression.Split('=');
        return sides.Length switch
        {
            1 => SolveExpression(expression),
            2 => SolveEquation(expression, sides[0], sides[1]),
            _ => throw new MathInputException("Solver_Syntax")
        };
    }

    /// <summary>
    /// Brings typed or photographed input to one notation. Unknown characters are an error:
    /// dropping them would silently answer a different question ("sin 30 + 2" is not "30 + 2").
    /// </summary>
    public static string Normalize(string text)
    {
        var normalized = string.Concat(text.Where(c => !char.IsWhiteSpace(c))).ToLowerInvariant()
            .Replace('х', 'x') // Cyrillic
            .Replace('×', '*').Replace('·', '*').Replace('∙', '*').Replace('⋅', '*')
            .Replace('÷', '/').Replace(':', '/')
            .Replace('−', '-').Replace('–', '-').Replace('—', '-')
            .Replace(',', '.')
            .Replace("²", "^2").Replace("³", "^3");

        normalized = TrailingQuestion().Replace(normalized, "");
        // "3x4" is how a photographed multiplication sign is read.
        normalized = MultiplicationCross().Replace(normalized, "*");

        if (normalized.Length == 0)
            throw new MathInputException("Solver_Empty");
        if (normalized.Length > MaxLength)
            throw new MathInputException("Solver_TooComplex");
        var unknown = normalized.FirstOrDefault(c => !char.IsAsciiDigit(c) && !"x+-*/^=().".Contains(c));
        if (unknown != default)
            throw new MathInputException("Solver_UnknownSymbol", unknown);
        return normalized;
    }

    private static SolutionResult SolveExpression(string expression)
    {
        var value = ExpressionParser.Parse(expression, out var operations);
        if (!value.IsConstant)
            return Result(expression, value.ToString(), [L.T("Solver_Simplify"), value.ToString()]);

        var steps = new List<string>();
        if (operations.Count > 1)
            steps.Add(L.T("Solver_Order"));
        steps.AddRange(operations);
        return Result(expression, value[0].ToDisplay(), steps);
    }

    private static SolutionResult SolveEquation(string equation, string left, string right)
    {
        var polynomial = ExpressionParser.Parse(left) - ExpressionParser.Parse(right);
        var steps = new List<string> { L.T("Solver_MoveLeft", $"{polynomial} = 0") };
        Rational a = polynomial[2], b = polynomial[1], c = polynomial[0];

        switch (polynomial.Degree)
        {
            case 0 when c.IsZero:
                steps.Add(L.T("Solver_Identity"));
                return Result(equation, L.T("Solver_Infinite"), steps);
            case 0:
                steps.Add(L.T("Solver_Contradiction", c));
                return Result(equation, L.T("Solver_NoSolution"), steps);
            case 1:
                var root = -c / b;
                if (b != Rational.One || !c.IsZero)
                    steps.Add(b == Rational.One ? $"x = {-c}" : $"{new Polynomial(0, b)} = {-c}");
                if (b != Rational.One)
                    steps.Add(L.T("Solver_DivideBoth", b, root.ToDisplay()));
                return Result(equation, $"x = {root.ToDisplay()}", steps);
            case 2:
                return SolveQuadratic(equation, a, b, c, steps);
            default:
                throw new MathInputException("Solver_Degree");
        }
    }

    private static SolutionResult SolveQuadratic(string equation, Rational a, Rational b, Rational c, List<string> steps)
    {
        steps.Add($"a = {a}, b = {b}, c = {c}");
        var discriminant = b * b - 4 * a * c;
        steps.Add($"D = b² - 4ac = {discriminant}");

        if (discriminant.Sign < 0)
        {
            steps.Add(L.T("Solver_NegativeD"));
            return Result(equation, L.T("Solver_NoRealRoots"), steps);
        }

        var twoA = 2 * a;
        if (discriminant.IsZero)
        {
            var root = -b / twoA;
            steps.Add($"x = -b / 2a = {root.ToDisplay()}");
            return Result(equation, $"x = {root.ToDisplay()}", steps);
        }

        if (TrySquareRoot(discriminant, out var squareRoot))
        {
            var roots = new[] { (-b - squareRoot) / twoA, (-b + squareRoot) / twoA }.Order().ToArray();
            steps.Add($"√D = {squareRoot}");
            steps.Add($"x₁ = {roots[0].ToDisplay()}, x₂ = {roots[1].ToDisplay()}");
            return Result(equation, $"x₁ = {roots[0].ToDisplay()}, x₂ = {roots[1].ToDisplay()}", steps);
        }

        var numeric = Math.Sqrt(discriminant.ToDouble());
        var values = new[] { (-b.ToDouble() - numeric) / twoA.ToDouble(), (-b.ToDouble() + numeric) / twoA.ToDouble() };
        Array.Sort(values);
        steps.Add($"x₁,₂ = (-b ± √D) / 2a = ({-b} ± √{Bracket(discriminant)}) / {Bracket(twoA)}");
        return Result(equation,
            $"x₁ ≈ {Rational.Approximate(values[0])}, x₂ ≈ {Rational.Approximate(values[1])}", steps);
    }

    private static string Bracket(Rational value) =>
        value.Sign < 0 || !value.IsInteger ? $"({value})" : value.ToString();

    private static bool TrySquareRoot(Rational value, out Rational root)
    {
        root = default;
        var numerator = IntegerSquareRoot(value.Numerator);
        var denominator = IntegerSquareRoot(value.Denominator);
        if (numerator * numerator != value.Numerator || denominator * denominator != value.Denominator)
            return false;
        root = new Rational(numerator, denominator);
        return true;
    }

    private static BigInteger IntegerSquareRoot(BigInteger value)
    {
        if (value < 2)
            return value;
        var estimate = BigInteger.One << (int)((value.GetBitLength() + 1) / 2);
        while (true)
        {
            var next = (estimate + value / estimate) >> 1;
            if (next >= estimate)
                return estimate;
            estimate = next;
        }
    }

    private static SolutionResult Result(string recognized, string answer, List<string> steps) =>
        new() { Recognized = recognized, Answer = answer, Steps = steps };

    [GeneratedRegex(@"=?\?*$")]
    private static partial Regex TrailingQuestion();
    [GeneratedRegex(@"(?<=\d)x(?=\d)")]
    private static partial Regex MultiplicationCross();
}
