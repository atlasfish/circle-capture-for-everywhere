using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CircleCapture;

internal sealed record QuickRequest(string Label, string Question);

internal sealed class QuickRequestStore(string dataDirectory, ILogger logger)
{
    private string FilePath => Path.Combine(dataDirectory, "quick-requests.json");

    public QuickRequest[] Load(bool isEnglish)
    {
        try
        {
            if (File.Exists(FilePath) &&
                JsonSerializer.Deserialize(File.ReadAllText(FilePath), CaptureSettingsJson.Default.QuickRequestArray) is { } saved)
                return saved;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not read circle capture quick requests.");
        }

        return ModText.DefaultQuickRequests(isEnglish);
    }

    public bool TrySave(QuickRequest[] requests)
    {
        try
        {
            Directory.CreateDirectory(dataDirectory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(requests, CaptureSettingsJson.Default.QuickRequestArray));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not save circle capture quick requests.");
            return false;
        }
    }
}
