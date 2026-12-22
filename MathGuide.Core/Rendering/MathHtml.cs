using System.Text;
using MathGuide.Content;
using MathGuide.Localization;

namespace MathGuide.Rendering;

/// <summary>
/// Builds the HTML shown in a MathView. All text is escaped; formulas stay as $...$ and are
/// typeset by the KaTeX copy bundled in Resources/Raw/katex, so it works offline.
/// </summary>
public static class MathHtml
{
    public static string Theory(Topic topic)
    {
        var body = new StringBuilder();
        foreach (var subtopic in topic.Subtopics)
        {
            body.Append($"<section><h2>{Encode(subtopic.Title.Current)}</h2>");
            AppendBadge(body, subtopic.Verification);
            foreach (var block in subtopic.Blocks)
                AppendBlock(body, block);
            body.Append("</section>");
        }
        return Page(body.ToString());
    }

    /// <param name="hints">How many hints to reveal.</param>
    public static string Problem(Problem problem, int hints = 0, bool showSolution = false, string? response = null)
    {
        var body = new StringBuilder();
        AppendBadge(body, problem.Verification);
        body.Append($"<p class=\"prompt\">{Text(problem.Prompt.Current)}</p>");

        if (problem.Type == ProblemType.Choice)
        {
            body.Append("<ol class=\"options\">");
            for (var i = 0; i < problem.Options.Count; i++)
            {
                var chosen = response == i.ToString();
                var state = showSolution && i == problem.CorrectOption ? "right" : showSolution && chosen ? "wrong" : chosen ? "chosen" : "";
                var mark = state switch { "right" => " ✓", "wrong" => " ✗", _ => "" };
                body.Append($"<li class=\"{state}\"><b>{OptionLetter(i)})</b> <span>{Text(problem.Options[i].Current)}{mark}</span></li>");
            }
            body.Append("</ol>");
        }

        for (var i = 0; i < Math.Min(hints, problem.Hints.Count); i++)
            body.Append($"<div class=\"block tip\"><h3>{Encode(L.T("Problem_HintN", i + 1))}</h3><p>{Text(problem.Hints[i].Current)}</p></div>");

        if (showSolution)
        {
            body.Append($"<h2>{Encode(L.T("Problem_Solution"))}</h2><ol class=\"steps\">");
            foreach (var step in problem.Steps)
            {
                body.Append($"<li>{Text(step.Text.Current)}");
                if (step.Rule is not null)
                    body.Append($"<div class=\"rule\">{Encode(L.T("Problem_Rule"))}: {Text(step.Rule.Current)}</div>");
                body.Append("</li>");
            }
            body.Append($"</ol><p class=\"answer\"><b>{Encode(L.T("Problem_Answer"))}:</b> {Text(problem.Answer.Current)}</p>");
        }

        return Page(body.ToString());
    }

    public static string OptionLetter(int index) => ((char)('A' + index)).ToString();

    private static void AppendBlock(StringBuilder body, TheoryBlock block)
    {
        var text = Text(block.Text.Current);
        body.Append(block.Kind switch
        {
            BlockKind.Formula => $"<div class=\"block formula\">{text}</div>",
            BlockKind.Example => $"<div class=\"block example\"><h3>{Encode(L.T("Theory_Example"))}</h3><p>{text}</p></div>",
            BlockKind.Tip => $"<div class=\"block tip\"><h3>{Encode(L.T("Theory_Tip"))}</h3><p>{text}</p></div>",
            _ => $"<p>{text}</p>"
        });
    }

    private static void AppendBadge(StringBuilder body, Verification verification)
    {
        var (style, text) = verification.Status switch
        {
            ReviewStatus.Official => ("ok", L.T("Status_Official", verification.Source ?? "")),
            ReviewStatus.Reviewed => ("ok", L.T("Status_Reviewed", verification.ReviewedBy ?? "", verification.ReviewedOn?.ToString("dd.MM.yyyy") ?? "")),
            _ => ("draft", L.T("Status_Draft"))
        };
        body.Append($"<p class=\"badge {style}\">{Encode(text)}</p>");
    }

    private static string Text(string text) => Encode(text).Replace("\n", "<br>");
    /// <summary>Unlike WebUtility.HtmlEncode this leaves ü, ö and ç readable.</summary>
    private static string Encode(string text) => text
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");

    private static string Page(string body) => $$"""
        <!DOCTYPE html>
        <html lang="{{L.Language}}">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <link rel="stylesheet" href="katex/katex.min.css">
        <style>{{Css}}</style>
        </head>
        <body>{{body}}
        <script src="katex/katex.min.js"></script>
        <script src="katex/auto-render.min.js"></script>
        <script>
        if (window.renderMathInElement)
          renderMathInElement(document.body, { throwOnError: false,
            delimiters: [{ left: "$$", right: "$$", display: true }, { left: "$", right: "$", display: false }] });
        </script>
        </body>
        </html>
        """;

    // Colours follow Resources/Styles/Colors.xaml.
    private const string Css = """
        * { box-sizing: border-box; }
        body { margin: 0 auto; padding: 4px 20px 24px; max-width: 760px; background: #F5F5F9; color: #16162B;
               font: 16px/1.55 system-ui, -apple-system, "Segoe UI", Roboto, sans-serif; overflow-wrap: break-word; }
        h2 { font-size: 19px; margin: 22px 0 8px; } h3 { font-size: 13px; margin: 0 0 4px; color: #4F5BD5; }
        p { margin: 8px 0; } .prompt { font-size: 18px; }
        .block { background: #fff; border: 1px solid #E7E7F0; border-radius: 16px; padding: 12px 16px; margin: 12px 0; }
        .block p { margin: 0; } .formula { text-align: center; overflow-x: auto; }
        .example { border-left: 4px solid #2AA7A0; } .tip { border-left: 4px solid #CFA96E; }
        .badge { display: inline-block; font-size: 12px; font-weight: 600; border-radius: 8px; padding: 3px 9px; margin: 4px 0; }
        .draft { background: #FFF1D6; color: #7A4B00; } .ok { background: #DDF5EA; color: #11603F; }
        .options { list-style: none; padding: 0; }
        .options li { display: flex; gap: 8px; background: #fff; border: 1.5px solid #E7E7F0; border-radius: 14px; padding: 10px 14px; margin: 8px 0; }
        .options .chosen { border-color: #4F5BD5; background: #EEEFFC; }
        .options .right { border-color: #1B8A5A; background: #E6F7EF; } .options .wrong { border-color: #C62F27; background: #FDECEB; }
        .steps { padding-left: 22px; } .steps li { margin: 12px 0; }
        .rule { color: #5A5A75; font-size: 14px; } .answer { background: #EEEFFC; border-radius: 14px; padding: 12px 16px; font-size: 18px; }
        .katex { font-size: 1.1em; } .katex-display { margin: 6px 0; overflow-x: auto; overflow-y: hidden; padding: 2px 0; }
        """;
}
