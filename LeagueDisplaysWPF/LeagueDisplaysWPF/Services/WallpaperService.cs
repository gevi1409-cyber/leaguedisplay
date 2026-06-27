using LeagueDisplaysWPF.Models;
using System.Net.Http;
using System.Runtime.InteropServices;

namespace LeagueDisplaysWPF.Services;

public class WallpaperService : IDisposable
{
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);
    const int SPI_SETDESKWALLPAPER = 0x0014;
    const int SPIF                 = 0x0003;

    static readonly HttpClient _http = new();
    readonly System.Threading.Timer _timer;
    AppSettings _settings;
    List<Champion> _champions;
    readonly Random _rng = new();

    public event Action<string>? StatusChanged;

    public WallpaperService(AppSettings settings, List<Champion> champions)
    {
        _settings   = settings;
        _champions  = champions;
        _timer      = new System.Threading.Timer(OnTick, null, Timeout.Infinite, Timeout.Infinite);
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        if (settings.WallpaperEnabled)
            StartTimer();
        else
            _timer.Change(Timeout.Infinite, Timeout.Infinite);
    }

    public void StartTimer()
    {
        var ms = _settings.WallpaperMinutes * 60 * 1000;
        _timer.Change(ms, ms);
    }

    async void OnTick(object? _) => await ChangeWallpaperAsync();

    public async Task ChangeWallpaperAsync()
    {
        var skins = GetPlaylistSkins();
        if (skins.Count == 0) return;

        var skin = skins[_rng.Next(skins.Count)];
        var url  = DataDragonService.GetSplashUrl(skin.ChampKey, skin.Num);

        try
        {
            StatusChanged?.Invoke($"Descargando fondo: {skin.ChampKey}...");
            var bytes = await _http.GetByteArrayAsync(url);
            await System.IO.File.WriteAllBytesAsync(ConfigService.WallpaperPath, bytes);
            SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, ConfigService.WallpaperPath, SPIF);
            StatusChanged?.Invoke($"Fondo actualizado: {skin.ChampKey}");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke($"Error: {ex.Message}");
        }
    }

    List<Skin> GetPlaylistSkins()
    {
        var col = _settings.GetActiveCollection();
        var result = new List<Skin>();

        foreach (var champ in _champions)
        {
            if (col.IncludeAll)
            {
                result.Add(new Skin { ChampKey = champ.Key, Num = 0, Name = "default" });
            }
            else
            {
                foreach (var skin in champ.Skins)
                {
                    if (col.ContainsSkin(champ.Key, skin.Num))
                        result.Add(skin);
                }
            }
        }
        return result;
    }

    public void Dispose() => _timer.Dispose();
}
