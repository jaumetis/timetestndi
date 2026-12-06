using System.Text.Json;

namespace TimeTestNDI;

/// <summary>Configuració desada a %AppData%\TimeTestNDI\settings.json.</summary>
public sealed class AppSettings
{
    public string Name { get; set; } = "EMET NDI TIMER";
    public string? Language { get; set; }   // "ca" / "es" / "en" (null = segons Windows)
    public string Groups { get; set; } = "";
    public int Width { get; set; } = 1920;
    public int Height { get; set; } = 1080;
    public string Fps { get; set; } = "50";
    public bool DropFrame { get; set; }
    public bool Audio { get; set; } = true;
    public int BeepHz { get; set; } = 1000;
    public int FlashFrames { get; set; } = 2;

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TimeTestNDI", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch { /* fitxer malmès: valors per defecte */ }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* no és crític */ }
    }
}
