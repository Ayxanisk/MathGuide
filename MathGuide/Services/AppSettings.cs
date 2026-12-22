using MathGuide.Localization;

namespace MathGuide.Services;

/// <summary>Small choices that are remembered between launches.</summary>
public static class AppSettings
{
    public static string Language
    {
        get => Preferences.Default.Get("language", L.Azerbaijani);
        set => Preferences.Default.Set("language", value);
    }

    public static int Grade
    {
        get => Math.Clamp(Preferences.Default.Get("grade", 5), 1, 11);
        set => Preferences.Default.Set("grade", value);
    }

    public static bool VerifiedOnly
    {
        get => Preferences.Default.Get("verified_only", false);
        set => Preferences.Default.Set("verified_only", value);
    }
}
