using System.IO;
using System.Text.Json;

namespace PolarFocus;

internal sealed record Settings(
    int Minutes = 25, bool Pin = true, bool Sound = true, bool CompletionDialog = true, int BreakMinutes = 5,
    int Preset1 = 15, int Preset2 = 25, int Preset3 = 45, int Preset4 = 60)
{
    public int[] PresetMinutes() => [Preset1, Preset2, Preset3, Preset4];

    public static bool AreValidPresets(int[] minutes) =>
        minutes.Length == 4 && minutes.All(FocusTimer.IsValidDuration) && minutes.Distinct().Count() == 4;
}

internal sealed class SettingsStore(string path)
{
    public Settings Load()
    {
        try
        {
            var defaults = new Settings();
            var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? defaults;
            if (!Settings.AreValidPresets(settings.PresetMinutes()))
                settings = settings with
                {
                    Preset1 = defaults.Preset1, Preset2 = defaults.Preset2,
                    Preset3 = defaults.Preset3, Preset4 = defaults.Preset4
                };
            return settings with
            {
                Minutes = FocusTimer.IsValidDuration(settings.Minutes) ? settings.Minutes : defaults.Minutes,
                BreakMinutes = FocusTimer.IsValidDuration(settings.BreakMinutes) ? settings.BreakMinutes : defaults.BreakMinutes
            };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public bool Save(Settings settings)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings));
            File.Move(temporary, path, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temporary); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }
}
