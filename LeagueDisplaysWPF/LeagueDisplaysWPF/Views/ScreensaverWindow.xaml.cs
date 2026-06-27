using LeagueDisplaysWPF.Models;
using LeagueDisplaysWPF.Services;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace LeagueDisplaysWPF.Views;

public partial class ScreensaverWindow : Window
{
    [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] static extern bool   GetClientRect(IntPtr hwnd, out RECT rect);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

    static readonly HttpClient _http = new();

    readonly AppSettings _settings;
    readonly List<(string Key, string Name, int Num, string Skin)> _playlist = new();
    int   _idx = 0;
    bool  _isA = true;
    bool  _firstMove = true;
    Point _lastMouse;
    System.Windows.Threading.DispatcherTimer? _timer;
    System.Windows.Threading.DispatcherTimer? _progressTimer;
    double _progressWidth;

    public ScreensaverWindow(System.Drawing.Rectangle bounds,
                             nint previewHwnd = 0)
    {
        InitializeComponent();
        _settings = ConfigService.Load();

        if (previewHwnd != 0)
        {
            WindowStyle     = WindowStyle.None;
            ResizeMode      = ResizeMode.NoResize;
            ShowInTaskbar   = false;
            RECT r; GetClientRect(previewHwnd, out r);
            Width = r.R; Height = r.B;
            Left  = 0;   Top    = 0;
            Loaded += (s, e) => SetParent(new System.Windows.Interop.WindowInteropHelper(this).Handle, previewHwnd);
        }
        else if (bounds != System.Drawing.Rectangle.Empty)
        {
            Left   = bounds.Left;
            Top    = bounds.Top;
            Width  = bounds.Width;
            Height = bounds.Height;
        }
        else
        {
            // Test mode – 80% of primary screen
            Width  = SystemParameters.PrimaryScreenWidth  * 0.8;
            Height = SystemParameters.PrimaryScreenHeight * 0.8;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.ToolWindow;
        }

        BuildPlaylist();
        Loaded += OnLoaded;
    }

    void BuildPlaylist()
    {
        var col      = _settings.GetActiveCollection();
        var ddragon  = new DataDragonService();
        var champs   = DataDragonService.GetFallbackPublic();

        foreach (var champ in champs)
        {
            if (col.IncludeAll || col.ContainsSkin(champ.Key, 0))
                _playlist.Add((champ.Key, champ.Name, 0, ""));
        }

        // Shuffle
        var rng = new Random();
        for (int i = _playlist.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (_playlist[i], _playlist[j]) = (_playlist[j], _playlist[i]);
        }
    }

    void OnLoaded(object s, RoutedEventArgs e)
    {
        Cursor = Cursors.None;

        if (_playlist.Count == 0) { Close(); return; }

        _progressWidth = ActualWidth;

        _ = ShowNextSlideAsync();

        // Slide timer
        _timer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(_settings.SlideSeconds)
        };
        _timer.Tick += async (ss, ee) => await ShowNextSlideAsync();
        _timer.Start();

        // Progress bar timer (updates every 100ms)
        double step = ActualWidth / (_settings.SlideSeconds * 10.0);
        _progressTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(100)
        };
        double progress = 0;
        _progressTimer.Tick += (ss, ee) =>
        {
            progress += step;
            if (progress > ActualWidth) progress = ActualWidth;
            ProgressBar.Width = progress;
        };
        _progressTimer.Start();
    }

    async Task ShowNextSlideAsync()
    {
        if (_playlist.Count == 0) return;

        var entry = _playlist[_idx % _playlist.Count];
        _idx++;

        // Reset progress bar
        ProgressBar.Width = 0;

        // Download image
        var url = DataDragonService.GetSplashUrl(entry.Key, entry.Num);
        BitmapImage? bmp = null;
        try
        {
            var bytes = await _http.GetByteArrayAsync(url);
            bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.StreamSource = new System.IO.MemoryStream(bytes);
            bmp.CacheOption  = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
        }
        catch { }

        if (bmp == null) return;

        // Swap slides
        var incoming = _isA ? SlideB : SlideA;
        var outgoing = _isA ? SlideA : SlideB;
        var scaleIn  = _isA ? ScaleB : ScaleA;
        _isA = !_isA;

        incoming.Source  = bmp;
        scaleIn.ScaleX   = 1.0;
        scaleIn.ScaleY   = 1.0;

        // Fade in
        incoming.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(1600))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });

        // Fade out
        outgoing.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(1600)));

        // Ken Burns on incoming
        var kb = new DoubleAnimation(1.0, 1.07, TimeSpan.FromSeconds(_settings.SlideSeconds + 2))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        scaleIn.BeginAnimation(ScaleTransform.ScaleXProperty, kb);
        scaleIn.BeginAnimation(ScaleTransform.ScaleYProperty,
            new DoubleAnimation(1.0, 1.07, TimeSpan.FromSeconds(_settings.SlideSeconds + 2)));

        // Champion name
        if (_settings.ShowChampionName)
        {
            ChampNameLabel.Text = entry.Name.ToUpper();
            SkinNameLabel.Text  = entry.Skin;
            ChampInfo.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(800))
                { BeginTime = TimeSpan.FromMilliseconds(500) });
        }
    }

    // ── Input handling ─────────────────────────────────────────────────────
    void OnKeyDown(object s, KeyEventArgs e)   => ExitScreensaver();
    void OnMouseDown(object s, MouseButtonEventArgs e) => ExitScreensaver();

    void OnMouseMove(object s, MouseEventArgs e)
    {
        if (_firstMove) { _lastMouse = e.GetPosition(this); _firstMove = false; return; }
        var p = e.GetPosition(this);
        if (Math.Abs(p.X - _lastMouse.X) > 6 || Math.Abs(p.Y - _lastMouse.Y) > 6)
            ExitScreensaver();
    }

    void ExitScreensaver()
    {
        _timer?.Stop();
        _progressTimer?.Stop();
        Cursor = Cursors.Arrow;
        Close();
    }
}
