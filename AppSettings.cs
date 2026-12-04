using System.IO;
using System.Text.Json;

namespace Voxline;

public sealed class VoxlineSettings
{
    public string Hotkey { get; set; } = "F9";
    public string HotkeyModifiers { get; set; } = "None";
    public string Language { get; set; } = "auto"; // Dictation language
    public string AppLanguage { get; set; } = "system";
    public string ModelProvider { get; set; } = "local";
    public string ApiModel { get; set; } = "gpt-transcribe";
    public bool CloudAudioAllowed { get; set; }
    public string InstagramUrl { get; set; } = "https://www.instagram.com/shivamm.codes/";
    public string GitHubUrl { get; set; } = "https://github.com/shivamm-codes";
    public string LinkedInUrl { get; set; } = "https://www.linkedin.com/in/shivammcodes/";
    public string EmailAddress { get; set; } = "shivamm.codes@gmail.com";
}

public static class SettingsStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Dictator", "settings.json");

    public static VoxlineSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                var legacy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Voxline", "settings.json");
                if (File.Exists(legacy)) { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!); File.Copy(legacy, FilePath); }
            }
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<VoxlineSettings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch { }
        return new();
    }

    public static void Save(VoxlineSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
    }
}
