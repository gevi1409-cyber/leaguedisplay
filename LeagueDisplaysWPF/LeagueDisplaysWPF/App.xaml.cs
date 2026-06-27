using LeagueDisplaysWPF.Services;
using LeagueDisplaysWPF.Views;
using System.Windows;

namespace LeagueDisplaysWPF;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Handle screensaver command-line args
        string arg = e.Args.Length > 0 ? e.Args[0].ToLower().TrimStart('/').TrimStart('-') : "";

        if (arg == "s")
        {
            // Screensaver mode – show on all screens
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            foreach (var screen in System.Windows.Forms.Screen.AllScreens)
            {
                var win = new ScreensaverWindow(screen.Bounds);
                win.Show();
            }
            return;
        }

        if (arg.StartsWith("p") && e.Args.Length > 1)
        {
            // Preview mode
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var win = new ScreensaverWindow(System.Drawing.Rectangle.Empty, previewHwnd: new nint(long.Parse(e.Args[1])));
            win.Show();
            return;
        }

        // Configurator mode – show splash then main window
        var splash = new SplashWindow();
        splash.Show();

        // Init services while splash plays
        var config  = ConfigService.Load();
        var ddragon = new DataDragonService();
        await ddragon.InitAsync();

        var main = new MainWindow(config, ddragon);
        MainWindow = main;

        splash.Close();
        main.Show();
    }
}
