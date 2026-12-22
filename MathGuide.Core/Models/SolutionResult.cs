namespace MathGuide.Models;

/// <summary>Результат разбора задачи умным калькулятором.</summary>
public class SolutionResult
{
    public string Recognized { get; set; } = "";
    public string Answer { get; set; } = "";
    public List<string> Steps { get; set; } = new();
}
