using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Rendering;

namespace MathGuide.Controls;

/// <summary>The right input for each problem type: A–E buttons, a number field or "solved on paper".</summary>
public sealed class AnswerInputView : ContentView
{
    private string? _response;

    /// <summary>Raised when the student changes the answer.</summary>
    public event EventHandler<string?>? ResponseChanged;
    /// <summary>Raised when the student presses "done" on the keyboard.</summary>
    public event EventHandler? Submitted;

    public void Show(Problem problem, string? response, bool enabled)
    {
        _response = response;
        Content = problem.Type switch
        {
            ProblemType.Choice => CreateOptions(problem, enabled),
            ProblemType.Coded => CreateEntry(enabled),
            _ => CreateWritten(enabled)
        };
    }

    private View CreateOptions(Problem problem, bool enabled)
    {
        var grid = new Grid { ColumnSpacing = 8 };
        for (var i = 0; i < problem.Options.Count; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var value = i.ToString();
            var button = new Button
            {
                Text = MathHtml.OptionLetter(i),
                IsEnabled = enabled,
                Style = FindStyle(value == _response ? "PrimaryAction" : "SecondaryAction"),
                Padding = 0
            };
            SemanticProperties.SetDescription(button,
                $"{MathHtml.OptionLetter(i)}: {MathText.ToPlain(problem.Options[i].Current)}");
            button.Clicked += (_, _) =>
            {
                SetResponse(value);
                for (var j = 0; j < grid.Count; j++)
                    ((Button)grid[j]).Style = FindStyle(grid[j] == button ? "PrimaryAction" : "SecondaryAction");
            };
            grid.Add(button, i);
        }
        return grid;
    }

    private Entry CreateEntry(bool enabled)
    {
        var entry = new Entry
        {
            Text = _response,
            Placeholder = L.T("Answer_Placeholder"),
            IsEnabled = enabled,
            MaxLength = 60,
            HeightRequest = 48,
            BackgroundColor = Colors.White,
            ReturnType = ReturnType.Done
        };
        SemanticProperties.SetDescription(entry, L.T("Answer_Placeholder"));
        entry.TextChanged += (_, e) => SetResponse(e.NewTextValue);
        entry.Completed += (_, _) => Submitted?.Invoke(this, EventArgs.Empty);
        return entry;
    }

    private Button CreateWritten(bool enabled)
    {
        var button = new Button { IsEnabled = enabled };
        void Refresh()
        {
            button.Text = L.T(_response is null ? "Answer_Written" : "Answer_WrittenDone");
            button.Style = FindStyle(_response is null ? "SecondaryAction" : "PrimaryAction");
        }
        button.Clicked += (_, _) =>
        {
            SetResponse(_response is null ? "written" : null);
            Refresh();
        };
        Refresh();
        return button;
    }

    private void SetResponse(string? value)
    {
        _response = string.IsNullOrWhiteSpace(value) ? null : value;
        ResponseChanged?.Invoke(this, _response);
    }

    private static Style FindStyle(string key) => (Style)Application.Current!.Resources[key];
}
