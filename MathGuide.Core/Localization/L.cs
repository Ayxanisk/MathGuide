using System.Globalization;
using System.Resources;

namespace MathGuide.Localization;

/// <summary>UI strings. Azerbaijani is the neutral language; other languages fall back to it.</summary>
public static class L
{
    public const string Azerbaijani = "az";
    public const string Russian = "ru";

    public static readonly IReadOnlyList<string> SupportedLanguages = [Azerbaijani, Russian];

    private static readonly ResourceManager Resources =
        new("MathGuide.Localization.AppStrings", typeof(L).Assembly);

    public static string Language { get; private set; } = Azerbaijani;

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo(Azerbaijani);

    public static void SetLanguage(string? language)
    {
        Language = language is not null && SupportedLanguages.Contains(language) ? language : Azerbaijani;
        Culture = CultureInfo.GetCultureInfo(Language);
    }

    /// <summary>Returns the string for <paramref name="key"/>, or the key itself when it is missing.</summary>
    public static string T(string key) => Resources.GetString(key, Culture) ?? key;

    public static string T(string key, params object[] args) => string.Format(Culture, T(key), args);
}
