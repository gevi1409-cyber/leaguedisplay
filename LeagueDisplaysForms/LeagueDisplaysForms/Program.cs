using LeagueDisplaysForms.Forms;
using LeagueDisplaysForms.Screensaver;
using LeagueDisplaysForms.Services;

namespace LeagueDisplaysForms;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // ── Parse screensaver args (/s /p /c) ────────────────────────────
        string mode = args.Length > 0
            ? args[0].ToLower().TrimStart('/').TrimStart('-')
            : "";

        if (mode == "s")
        {
            // Screensaver: one window per screen
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            foreach (var screen in Screen.AllScreens)
            {
                var win = new ScreensaverForm(screen.Bounds);
                win.Show();
            }
            Application.Run();
            return;
        }

        if (mode.StartsWith("p") && args.Length > 1)
        {
            // Preview in screensaver settings panel
            var hwnd = new IntPtr(long.Parse(args[1]));
            Application.Run(new ScreensaverForm(Rectangle.Empty, hwnd));
            return;
        }

        // ── Configurator mode ─────────────────────────────────────────────
        // /tray  → launched at Windows startup: skip splash, open silently in tray
        bool startInTray = args.Any(a => string.Equals(a, "/tray", StringComparison.OrdinalIgnoreCase)
                                      || string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));

        // Keep the .scr file next to the .exe in sync so Windows always runs the latest build
        ConfigService.SyncScrFile();

        SplashForm? splash = null;
        if (!startInTray)
        {
            splash = new SplashForm();
            splash.Show();
            splash.Refresh();
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();

        splash?.SetStatus("Cargando datos de campeones...");
        var settings = ConfigService.Load();
        var ddragon  = new DataDragonService();
        ddragon.InitSync();   // sets Champions instantly; fires async version check in bg

        splash?.SetStatus("Preparando caché de imágenes...");

        // Clear thumbnail cache on first run so broken thumbnails get re-downloaded
        try
        {
            var thumbDir = ConfigService.ThumbnailDir;
            if (Directory.Exists(thumbDir))
            {
                // Only delete files smaller than 5KB — those are likely failed/corrupt downloads
                foreach (var f in Directory.GetFiles(thumbDir, "*.jpg"))
                    if (new FileInfo(f).Length < 5000) File.Delete(f);
            }
        }
        catch { }

        // Keep splash visible for at least 3.5 s (skipped when starting in tray mode)
        if (!startInTray)
        {
            splash?.SetStatus("Iniciando League Displays...");
            const int MinSplashMs = 3500;
            while (sw.ElapsedMilliseconds < MinSplashMs)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(16);   // ~60 fps repaint cadence
            }
        }

        splash?.Close();
        Application.Run(new MainForm(settings, ddragon, startMinimized: startInTray));
    }
}
