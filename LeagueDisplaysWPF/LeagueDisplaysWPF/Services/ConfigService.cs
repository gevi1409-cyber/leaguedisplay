using LeagueDisplaysWPF.Models;
using System.IO;
using System.Text.Json;

namespace LeagueDisplaysWPF.Services;

public static class ConfigService
{
    static readonly string AppDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LeagueDisplays");

    public static string ConfigPath    => Path.Combine(AppDir, "settings.json");
    public static string CacheDir      => Path.Combine(AppDir, "cache");
    public static string ThumbnailDir  => Path.Combine(AppDir, "thumbnails");
    public static string WallpaperPath => Path.Combine(AppDir, "current_wallpaper.jpg");

    static readonly JsonSerializerOptions _json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static AppSettings Load()
    {
        EnsureDirs();
        if (!File.Exists(ConfigPath)) return new AppSettings();
        try
        {
            var json = File.ReadAllText(ConfigPath);
            return JsonSerializer.Deserialize<AppSettings>(json, _json) ?? new AppSettings();
        }
        catch { return new AppSettings(); }
    }

    public static void Save(AppSettings settings)
    {
        EnsureDirs();
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(settings, _json));
    }

    static void EnsureDirs()
    {
        Directory.CreateDirectory(AppDir);
        Directory.CreateDirectory(CacheDir);
        Directory.CreateDirectory(ThumbnailDir);
    }

    public static string GetThumbnailPath(string champKey, int skinNum)
        => Path.Combine(ThumbnailDir, $"{champKey}_{skinNum}.jpg");
}
