using System.Text.Json.Serialization;

namespace CircleCapture;

internal sealed record SendPreferences(bool AutomaticallySend = false, decimal DelaySeconds = 1, string Language = "auto")
{
    public const decimal MaxDelaySeconds = 60;
    public const string AutoLanguage = "auto";
    public const string ChineseLanguage = "zh-hans";
    public const string EnglishLanguage = "en";

    public static string NormalizeLanguage(string? language) => language?.Trim().ToLowerInvariant() switch
    {
        ChineseLanguage => ChineseLanguage,
        EnglishLanguage => EnglishLanguage,
        _ => AutoLanguage
    };
}

[JsonSerializable(typeof(SendPreferences))]
[JsonSerializable(typeof(QuickRequest[]))]
internal sealed partial class CaptureSettingsJson : JsonSerializerContext;
