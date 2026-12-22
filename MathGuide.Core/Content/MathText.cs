using System.Text;
using System.Text.RegularExpressions;

namespace MathGuide.Content;

/// <summary>Turns text with LaTeX into plain text for lists, search and screen readers.</summary>
public static partial class MathText
{
    private static readonly (string Latex, string Plain)[] Symbols =
    [
        (@"\cdot", "·"), (@"\times", "×"), (@"\div", ":"), (@"\pm", "±"), (@"\leq", "≤"), (@"\geq", "≥"),
        (@"\le", "≤"), (@"\ge", "≥"), (@"\neq", "≠"), (@"\ne", "≠"), (@"\approx", "≈"), (@"\infty", "∞"),
        (@"\int", "∫"), (@"\in", "∈"), (@"\pi", "π"), (@"\alpha", "α"), (@"\beta", "β"), (@"\gamma", "γ"),
        (@"\varphi", "φ"), (@"\Delta", "Δ"), (@"\sigma", "σ"), (@"\sum", "∑"), (@"\angle", "∠"),
        (@"\parallel", "∥"), (@"\perp", "⊥"), (@"\triangle", "△"), (@"\Rightarrow", "⇒"), (@"\to", "→"),
        (@"\cup", "∪"), (@"\cap", "∩"), (@"\ldots", "…"), (@"\dots", "…"), (@"\left", ""), (@"\right", ""),
        (@"\limits", ""), (@"\quad", " "), (@"\,", " "), (@"\;", " "), (@"\%", "%"), (@"\{", "{"), (@"\}", "}")
    ];

    private const string Digits = "0123456789+-n,";
    private const string Superscripts = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻ⁿ,";
    private const string Subscripts = "₀₁₂₃₄₅₆₇₈₉₊₋ₙ,";

    public static string ToPlain(string text)
    {
        if (!text.Contains('$'))
            return text;

        var result = new StringBuilder();
        var parts = text.Split('$');
        for (var i = 0; i < parts.Length; i++)
            result.Append(i % 2 == 0 ? parts[i] : Formula(parts[i]));
        return Spaces().Replace(result.ToString(), " ").Trim();
    }

    private static string Formula(string latex)
    {
        var text = latex.Replace("{,}", ",").Replace(@"^\circ", "°").Replace(@"^{\circ}", "°");

        // Innermost groups first, so nested fractions and roots unwrap from the inside out.
        for (var previous = ""; previous != text;)
        {
            previous = text;
            text = Fraction().Replace(text, m => $"{Wrap(m.Groups[1].Value)}/{Wrap(m.Groups[2].Value)}");
            text = Root().Replace(text, m => $"{m.Groups[1].Value switch { "3" => "∛", _ => "√" }}{Wrap(m.Groups[2].Value)}");
            text = Named().Replace(text, "$1");
            text = Power().Replace(text, m => Script(m.Groups[1].Value + m.Groups[2].Value, Superscripts, "^"));
            text = Index().Replace(text, m => Script(m.Groups[1].Value + m.Groups[2].Value, Subscripts, "_"));
        }

        foreach (var (command, plain) in Symbols)
            text = Regex.Replace(text, Regex.Escape(command) + (char.IsLetter(command[^1]) ? "(?![a-zA-Z])" : ""), plain);
        return text.Replace("\\", "");
    }

    private static string Wrap(string value) =>
        value.Length <= 1 || value.All(c => char.IsLetterOrDigit(c) || c == ',') ? value : $"({value})";

    private static string Script(string value, string alphabet, string marker) =>
        value.All(c => Digits.Contains(c))
            ? string.Concat(value.Select(c => alphabet[Digits.IndexOf(c)]))
            : marker + Wrap(value);

    [GeneratedRegex(@"\\[dt]?frac\{([^{}]*)\}\{([^{}]*)\}")]
    private static partial Regex Fraction();
    [GeneratedRegex(@"\\sqrt(?:\[([^\]]*)\])?\{([^{}]*)\}")]
    private static partial Regex Root();
    [GeneratedRegex(@"\\(?:text|mathrm|mathbb|vec|overline|operatorname)\{([^{}]*)\}")]
    private static partial Regex Named();
    [GeneratedRegex(@"\^(?:\{([^{}]*)\}|([^{}\\]))")]
    private static partial Regex Power();
    [GeneratedRegex(@"_(?:\{([^{}]*)\}|([^{}\\]))")]
    private static partial Regex Index();
    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
