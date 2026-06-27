using LeagueDisplaysForms.Models;
using System.Net.Http;
using System.Runtime.InteropServices;

namespace LeagueDisplaysForms.Services;

/// <summary>
/// Manages the Windows desktop wallpaper using the native IDesktopWallpaper COM API.
/// Selected skins are copied to a local slideshow folder; Windows handles rotation natively,
/// including when the app is closed.
/// </summary>
public class WallpaperService : IDisposable
{
    // ── COM & PInvoke declarations ─────────────────────────────────────────

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }

    /// <summary>
    /// Opaque handle — we only pass IShellItemArray through, never call its methods.
    /// </summary>
    [ComImport, Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemArray { }

    [ComImport, Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")]
    class DesktopWallpaperImpl { }

    /// <summary>
    /// IDesktopWallpaper — vtable order must match shobjidl_core.h exactly.
    /// </summary>
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorId,
                          [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);
        void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorId,
                          [MarshalAs(UnmanagedType.LPWStr)] out string wallpaper);
        void GetMonitorDevicePathAt(uint monitorIndex,
                                    [MarshalAs(UnmanagedType.LPWStr)] out string monitorId);
        void GetMonitorDevicePathCount(out uint count);
        void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorId, out RECT rect);
        void SetBackgroundColor(uint color);
        void GetBackgroundColor(out uint color);
        void SetPosition(uint position);
        void GetPosition(out uint position);
        void SetSlideshow([MarshalAs(UnmanagedType.Interface)] IShellItemArray items);
        void GetSlideshow([MarshalAs(UnmanagedType.Interface)] out IShellItemArray items);
        void SetSlideshowOptions(uint options, uint slideshowTick);
        void GetSlideshowOptions(out uint options, out uint slideshowTick);
        void AdvanceSlideshow([MarshalAs(UnmanagedType.LPWStr)] string? monitorId, uint direction);
        void GetStatus(out uint state);
        void Enable([MarshalAs(UnmanagedType.Bool)] bool enable);
    }

    /// <summary>Create an absolute PIDL from a file path (shell32).</summary>
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr ILCreateFromPathW(string pszPath);

    /// <summary>Free a PIDL allocated by ILCreateFromPathW.</summary>
    [DllImport("shell32.dll")]
    static extern void ILFree(IntPtr pidl);

    /// <summary>Create an IShellItemArray from an array of absolute PIDLs (shell32).</summary>
    [DllImport("shell32.dll")]
    static extern int SHCreateShellItemArrayFromIDLists(
        uint cidl,
        [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] IntPtr[] rgpidl,
        out IShellItemArray ppsiItemArray);

    // DESKTOP_WALLPAPER_POSITION codes from shobjidl_core.h
    static uint PositionCode(string fit) => fit switch
    {
        "Center"  => 0, "Tile"    => 1, "Stretch" => 2,
        "Fit"     => 3, "Fill"    => 4, "Span"    => 5,
        _         => 4   // default: Fill
    };

    // ── Fields ─────────────────────────────────────────────────────────────

    static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };
    readonly AppSettings    _settings;
    readonly List<Champion> _champions;

    public event Action<string>? StatusChanged;

    public WallpaperService(AppSettings settings, List<Champion> champions)
    {
        _settings  = settings;
        _champions = champions;
    }

    // ── Public API ─────────────────────────────────────────────────────────

    /// <summary>
    /// Syncs selected skins to <see cref="ConfigService.SlideshowDir"/> and activates the
    /// Windows native desktop slideshow pointing at that folder.
    /// Images already present and valid are skipped (fast on subsequent calls).
    /// </summary>
    public async Task ApplySlideshowAsync()
    {
        var col = _settings.GetActiveCollection();

        List<(string key, int num)> targets;
        if (col.IncludeAll || col.SkinIds.Count == 0)
        {
            targets = _champions.Select(c => (c.Key, 0)).ToList();
        }
        else
        {
            targets = col.SkinIds.Select(id =>
            {
                var p = id.Split('_');
                int n = p.Length > 1 && int.TryParse(p[1], out int v) ? v : 0;
                return (p[0], n);
            }).ToList();
        }

        if (targets.Count == 0)
        {
            StatusChanged?.Invoke("⚠  Sin selección — elige skins primero");
            return;
        }

        var dir = ConfigService.SlideshowDir;
        Directory.CreateDirectory(dir);

        // Remove images that are no longer in the current selection
        var wanted = targets.Select(t => $"{t.key}_{t.num}.jpg").ToHashSet();
        foreach (var f in Directory.GetFiles(dir, "*.jpg"))
            if (!wanted.Contains(Path.GetFileName(f)))
                try { File.Delete(f); } catch { }

        // Copy / download missing images
        StatusChanged?.Invoke($"⬇  Preparando {targets.Count} imágenes...");
        int done = 0;

        await Task.WhenAll(targets.Chunk(8).Select(batch =>
            Task.WhenAll(batch.Select(async t =>
            {
                var dest = Path.Combine(dir, $"{t.key}_{t.num}.jpg");

                // Skip if already present and valid
                if (File.Exists(dest) && new FileInfo(dest).Length > 10_000)
                {
                    Interlocked.Increment(ref done);
                    return;
                }

                // Prefer local splash cache (pre-downloaded on startup)
                var cached = ConfigService.SplashPath(t.key, t.num);
                if (File.Exists(cached) && new FileInfo(cached).Length > 10_000)
                {
                    try { File.Copy(cached, dest, overwrite: true); } catch { }
                }
                else
                {
                    try
                    {
                        var bytes = await _http.GetByteArrayAsync(
                            DataDragonService.SplashUrl(t.key, t.num));
                        if (bytes.Length > 10_000)
                            await File.WriteAllBytesAsync(dest, bytes);
                    }
                    catch { }
                }

                int n = Interlocked.Increment(ref done);
                if (n % 20 == 0 || n == targets.Count)
                    StatusChanged?.Invoke($"⬇  Preparando imágenes... {n}/{targets.Count}");
            }))));

        ApplyNativeSlideshow();
    }

    /// <summary>
    /// Pushes the current interval / shuffle / fit settings to the active Windows slideshow
    /// without re-copying any files. Call after changing settings sliders.
    /// </summary>
    public void UpdateOptions()
    {
        try
        {
            var dw = (IDesktopWallpaper)new DesktopWallpaperImpl();
            dw.SetSlideshowOptions(
                _settings.WallpaperRandom ? 1u : 0u,
                (uint)(_settings.WallpaperMinutes * 60_000));
            dw.SetPosition(PositionCode(_settings.WallpaperFit));
        }
        catch { /* slideshow may not be active yet */ }
    }

    /// <summary>
    /// Advances the Windows slideshow to the next image — instant, no download needed.
    /// </summary>
    public void Advance()
    {
        try
        {
            var dw = (IDesktopWallpaper)new DesktopWallpaperImpl();
            dw.AdvanceSlideshow(null, 0); // 0 = DSSF_FORWARD
        }
        catch { }
    }

    // ── Private ────────────────────────────────────────────────────────────

    void ApplyNativeSlideshow()
    {
        var files = Directory.GetFiles(ConfigService.SlideshowDir, "*.jpg");
        if (files.Length == 0)
        {
            StatusChanged?.Invoke("⚠  No se descargaron imágenes — revisa la conexión");
            return;
        }

        // Build PIDL array for every image file
        var pidls = files
            .Select(ILCreateFromPathW)
            .Where(p => p != IntPtr.Zero)
            .ToArray();

        try
        {
            int hr = SHCreateShellItemArrayFromIDLists((uint)pidls.Length, pidls,
                                                       out var array);
            if (hr != 0)
            {
                StatusChanged?.Invoke($"⚠  No se pudo crear el carrusel (HRESULT 0x{hr:X8})");
                return;
            }

            var dw = (IDesktopWallpaper)new DesktopWallpaperImpl();
            dw.SetSlideshow(array);
            dw.SetSlideshowOptions(
                _settings.WallpaperRandom ? 1u : 0u,
                (uint)(_settings.WallpaperMinutes * 60_000));
            dw.SetPosition(PositionCode(_settings.WallpaperFit));

            StatusChanged?.Invoke(
                $"🖼  Carrusel activo — {files.Length} skin{(files.Length != 1 ? "s" : "")}");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke($"⚠  Error COM: {ex.Message}");
        }
        finally
        {
            foreach (var p in pidls)
                if (p != IntPtr.Zero) ILFree(p);
        }
    }

    public void Dispose() { /* no unmanaged resources */ }
}
