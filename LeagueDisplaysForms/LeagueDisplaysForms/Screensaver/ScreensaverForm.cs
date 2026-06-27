using LeagueDisplaysForms.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Runtime.InteropServices;

namespace LeagueDisplaysForms.Screensaver;

/// <summary>
/// Full-screen screensaver using WebView2 (Edge embedded).
/// Renders the HTML screensaver with Ken Burns, crossfade, champion names.
/// </summary>
public class ScreensaverForm : Form
{
    [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] static extern bool   GetClientRect(IntPtr hwnd, out RECT r);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

    WebView2? _webView;
    Point     _lastMouse;
    bool      _firstMove = true;

    public ScreensaverForm(Rectangle bounds, IntPtr previewHwnd = default)
    {
        BackColor       = Color.Black;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar   = false;

        if (previewHwnd != default)
        {
            GetClientRect(previewHwnd, out RECT r);
            Size = new Size(r.R, r.B);
            Location = new Point(0, 0);
            Load += (s, e) => SetParent(Handle, previewHwnd);
        }
        else if (bounds != Rectangle.Empty)
        {
            Bounds = bounds;
            TopMost = true;
        }
        else
        {
            // Test / dialog mode
            Size = new Size((int)(Screen.PrimaryScreen!.Bounds.Width * 0.8),
                            (int)(Screen.PrimaryScreen!.Bounds.Height * 0.8));
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            TopMost = false;
        }

        // Input handlers
        KeyPreview  = true;
        KeyDown    += (s,e) => ExitSaver();
        MouseClick += (s,e) => ExitSaver();
        MouseMove  += OnMouseMove;

        Load += OnLoad;
    }

    async void OnLoad(object? s, EventArgs e)
    {
        Cursor.Hide();

        _webView = new WebView2 { Dock = DockStyle.Fill };
        Controls.Add(_webView);

        // Kick off animated-splash map fetch in parallel with WebView2 init.
        // On first run this downloads CDragon skins.json (~5 MB); subsequent runs
        // return instantly from the 24-hour disk cache.
        var animMapTask = DataDragonService.FetchAnimatedSplashMapAsync();

        await _webView.EnsureCoreWebView2Async();
        _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        _webView.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;

        // Wait for the map with a 5-second cap so the screensaver never hangs
        Dictionary<string, string> animMap;
        try   { animMap = await animMapTask.WaitAsync(TimeSpan.FromSeconds(5)); }
        catch { animMap = new(); }

        var cfg  = ConfigService.Load();
        var html = ScreensaverHtmlBuilder.Build(cfg, animMap,
            cfg.AnimatedSkinIds.Count > 0 ? cfg.AnimatedSkinIds : null);

        // Serve the HTML via a fake https:// URL so the page gets a real origin.
        // NavigateToString produces a null-origin page that Chromium blocks from loading
        // external HTTPS video sources — the virtual host trick avoids that restriction.
        const string FakeUrl = "https://leaguedisplays.local/screensaver";
        _webView.CoreWebView2.AddWebResourceRequestedFilter(
            FakeUrl, CoreWebView2WebResourceContext.Document);
        _webView.CoreWebView2.WebResourceRequested += (s, e) =>
        {
            if (!e.Request.Uri.StartsWith("https://leaguedisplays.local/")) return;
            var bytes  = System.Text.Encoding.UTF8.GetBytes(html);
            var stream = new System.IO.MemoryStream(bytes);
            e.Response = _webView!.CoreWebView2.Environment.CreateWebResourceResponse(
                stream, 200, "OK", "Content-Type: text/html; charset=utf-8");
        };
        _webView.CoreWebView2.Navigate(FakeUrl);
    }

    void OnMouseMove(object? s, MouseEventArgs e)
    {
        if (_firstMove) { _lastMouse = e.Location; _firstMove = false; return; }
        if (Math.Abs(e.X - _lastMouse.X) > 6 || Math.Abs(e.Y - _lastMouse.Y) > 6)
            ExitSaver();
    }

    void ExitSaver()
    {
        Cursor.Show();
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Cursor.Show();
        base.OnFormClosed(e);
        if (Application.OpenForms.Count == 0) Application.Exit();
    }
}
