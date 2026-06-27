using LeagueDisplaysForms.Models;
using Microsoft.Win32;
using System.Text.Json;

namespace LeagueDisplaysForms.Services;

public static class ConfigService
{
    // ── Windows auto-start (HKCU Run key) ────────────────────────────────────

    const string RunRegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    const string AppRegistryName = "LeagueDisplays";

    /// <summary>Returns the full path of the running .exe (not the .dll).</summary>
    public static string GetExePath() =>
        Environment.ProcessPath
        ?? System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName
        ?? System.Reflection.Assembly.GetExecutingAssembly().Location
               .Replace(".dll", ".exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Returns the path where the .scr copy should live (same folder as the .exe, same name but .scr).
    /// </summary>
    public static string GetScrPath()
    {
        var exe = GetExePath();
        return Path.ChangeExtension(exe, ".scr");
    }

    /// <summary>
    /// Copies the running .exe over the .scr file next to it so the Windows screensaver
    /// is always in sync with the current build. Called on every non-screensaver startup.
    /// Silently swallows errors (e.g. permission denied, file in use).
    /// </summary>
    public static void SyncScrFile()
    {
        try
        {
            var src = GetExePath();
            var dst = GetScrPath();
            // Skip if already identical (same size + timestamp)
            if (File.Exists(dst))
            {
                var si = new FileInfo(src);
                var di = new FileInfo(dst);
                if (si.Length == di.Length && si.LastWriteTimeUtc == di.LastWriteTimeUtc) return;
            }
            File.Copy(src, dst, overwrite: true);
        }
        catch { }
    }

    /// <summary>True if LeagueDisplays is registered in the Windows startup Run key.</summary>
    public static bool IsAutoStartEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, writable: false);
            return key?.GetValue(AppRegistryName) != null;
        }
        catch { return false; }
    }

    /// <summary>
    /// Adds or removes the Windows startup entry.
    /// When enabled, the app is launched with /tray so it starts silently in the system tray.
    /// </summary>
    public static void SetAutoStart(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, writable: true);
            if (key == null) return;
            if (enable)
                key.SetValue(AppRegistryName, $"\"{GetExePath()}\" /tray");
            else
                key.DeleteValue(AppRegistryName, throwOnMissingValue: false);
        }
        catch { }
    }


    static readonly string _dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LeagueDisplays");

    public static string DataDir        => _dir;
    public static string ConfigPath     => Path.Combine(_dir, "settings.json");
    public static string ThumbnailDir   => Path.Combine(_dir, "thumbnails");
    public static string SplashDir      => Path.Combine(_dir, "splash");
    public static string SlideshowDir   => Path.Combine(_dir, "slideshow");
    public static string WallpaperPath  => Path.Combine(_dir, "wallpaper.jpg");

    public static string SkinDataPath(string version) =>
        Path.Combine(_dir, $"skins_{version}.json");

    public static string PreviousSkinDataPath() =>
        Path.Combine(_dir, "previous_skins.json");

    static readonly JsonSerializerOptions _opts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static AppSettings Load()
    {
        EnsureDirs();
        if (!File.Exists(ConfigPath)) return new AppSettings();
        try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigPath), _opts) ?? new(); }
        catch { return new(); }
    }

    public static void Save(AppSettings s)
    {
        EnsureDirs();
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(s, _opts));
    }

    public static string ThumbnailPath(string key, int num) =>
        Path.Combine(ThumbnailDir, $"{key}_{num}.jpg");

    public static string SplashPath(string key, int num) =>
        Path.Combine(SplashDir, $"{key}_{num}.jpg");

    static void EnsureDirs()
    {
        Directory.CreateDirectory(_dir);
        Directory.CreateDirectory(ThumbnailDir);
        Directory.CreateDirectory(SplashDir);
        Directory.CreateDirectory(SlideshowDir);
    }
}
