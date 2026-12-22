using MathGuide.Localization;

namespace MathGuide.Solving;

/// <summary>The input cannot be solved. The message is localized and safe to show to the student.</summary>
public sealed class MathInputException(string key, params object[] args) : Exception(L.T(key, args))
{
    public string Key { get; } = key;
}
