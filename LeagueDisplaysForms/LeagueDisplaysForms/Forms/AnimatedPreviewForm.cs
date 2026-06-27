using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace LeagueDisplaysForms.Forms;

/// <summary>
/// Modal dialog that plays a League of Legends animated splash art (.webm from CommunityDragon).
///
/// Loading UX:
///   A native WinForms overlay covers the WebView2 from frame 0 (before the WebView2 process
///   even starts). Once the video fires its "playing" event, JS posts a message back to C#
///   via window.chrome.webview.postMessage, and we fade + hide the overlay natively.
///
/// Why the virtual-host trick?
///   NavigateToString gives the page a null origin; Chromium blocks media loads from null-origin
///   pages to external HTTPS URLs. We intercept a fake "https://leaguedisplays.local/preview"
///   URL via WebResourceRequested and return our HTML — the page gets origin
///   "https://leaguedisplays.local" and can freely load CDragon video.
/// </summary>
public class AnimatedPreviewForm : Form
{
    const string FakeOrigin = "https://leaguedisplays.local";
    const string FakeUrl    = "https://leaguedisplays.local/preview";

    readonly WebView2 _web;
    readonly Panel    _overlay;
    readonly string   _videoUrl;

    public AnimatedPreviewForm(string videoUrl, string title)
    {
        _videoUrl     = videoUrl;
        Text          = title;
        Size          = new Size(1280, 760);
        MinimumSize   = new Size(640, 400);
        StartPosition = FormStartPosition.CenterParent;
        BackColor     = Color.Black;
        KeyPreview    = true;

        // ── WebView2 ──────────────────────────────────────────────────────────
        _web = new WebView2 { Dock = DockStyle.Fill };
        Controls.Add(_web);

        // ── Native overlay (visible from frame 0, before WebView2 starts) ────
        _overlay = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Color.FromArgb(8, 14, 24)
        };

        // Spinning ring drawn with a Timer + custom paint
        var ring  = new SpinnerPanel { Size = new Size(48, 48) };
        var label = new Label
        {
            Text      = "CARGANDO",
            ForeColor = Color.FromArgb(120, 200, 170, 110),
            Font      = new Font("Segoe UI", 10f, FontStyle.Regular),
            AutoSize  = true
        };
        _overlay.Controls.AddRange([ring, label]);
        _overlay.Resize += (_, _) =>
        {
            ring.Location  = new Point((_overlay.Width - ring.Width)  / 2,
                                       (_overlay.Height - ring.Height) / 2 - 16);
            label.Location = new Point((_overlay.Width - label.Width)  / 2,
                                       ring.Bottom + 12);
        };
        Controls.Add(_overlay);
        _overlay.BringToFront();

        KeyDown    += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        FormClosed += (s, e) => { try { _web.Dispose(); } catch { } };
        Load       += OnLoad;
    }

    async void OnLoad(object? sender, EventArgs e)
    {
        try
        {
            await _web.EnsureCoreWebView2Async();
            _web.CoreWebView2.Settings.IsStatusBarEnabled               = false;
            _web.CoreWebView2.Settings.AreDefaultContextMenusEnabled    = false;
            _web.CoreWebView2.Settings.IsZoomControlEnabled             = false;
            _web.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;

            // When JS fires "playing", hide the overlay
            _web.CoreWebView2.WebMessageReceived += OnWebMessage;

            // Serve HTML via virtual URL → real https:// origin → CDragon video loads
            _web.CoreWebView2.AddWebResourceRequestedFilter(
                FakeUrl, CoreWebView2WebResourceContext.Document);
            _web.CoreWebView2.WebResourceRequested += OnWebResourceRequested;
            _web.CoreWebView2.Navigate(FakeUrl);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "No se pudo inicializar el reproductor de video:\n\n" + ex.Message,
                "Error — Fondos Animados",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            Close();
        }
    }

    void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (e.TryGetWebMessageAsString() != "playing") return;
        _web.CoreWebView2.WebMessageReceived -= OnWebMessage;
        // Fade the overlay out over 350 ms
        var t = new System.Windows.Forms.Timer { Interval = 16 };
        double alpha = 255;
        t.Tick += (_, _) =>
        {
            alpha -= 255.0 / (350.0 / 16);
            if (alpha <= 0) { t.Stop(); _overlay.Visible = false; return; }
            try { _overlay.BackColor = Color.FromArgb((int)alpha, _overlay.BackColor.R,
                                                      _overlay.BackColor.G, _overlay.BackColor.B); }
            catch { t.Stop(); _overlay.Visible = false; }
        };
        t.Start();
    }

    void OnWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        if (!e.Request.Uri.StartsWith(FakeOrigin)) return;
        _web.CoreWebView2.WebResourceRequested -= OnWebResourceRequested;

        byte[] bytes  = System.Text.Encoding.UTF8.GetBytes(BuildHtml());
        var    stream = new System.IO.MemoryStream(bytes);
        e.Response    = _web.CoreWebView2.Environment.CreateWebResourceResponse(
            stream, 200, "OK", "Content-Type: text/html; charset=utf-8");
    }

    string BuildHtml() =>
        "<!DOCTYPE html><html><head><meta charset='utf-8'>" +
        "<style>" +
        "*{margin:0;padding:0;box-sizing:border-box}" +
        "html,body{width:100%;height:100%;background:#000;overflow:hidden}" +
        "video{position:fixed;top:0;left:0;width:100%;height:100%;object-fit:contain;background:#000}" +
        ".hint{position:fixed;bottom:14px;right:18px;" +
        "color:rgba(200,170,110,0.45);font:11px 'Segoe UI',sans-serif;pointer-events:none;z-index:99}" +
        "</style></head><body>" +
        "<video id='v' autoplay loop muted playsinline src=\"" + _videoUrl + "\"></video>" +
        "<div class='hint'>ESC &middot; cerrar</div>" +
        "<script>" +
        "document.getElementById('v').addEventListener('playing',function(){" +
        "  window.chrome.webview.postMessage('playing');" +
        "},{once:true});" +
        "</script>" +
        "</body></html>";

    // ── Lightweight GDI+ spinning ring ────────────────────────────────────────
    sealed class SpinnerPanel : Panel
    {
        readonly System.Windows.Forms.Timer _t;
        float _angle;

        public SpinnerPanel()
        {
            DoubleBuffered = true;
            BackColor      = Color.Transparent;
            _t = new System.Windows.Forms.Timer { Interval = 16 };
            _t.Tick += (_, _) => { _angle = (_angle + 6f) % 360f; Invalidate(); };
            _t.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int m = 4;
            var r = new Rectangle(m, m, Width - m * 2, Height - m * 2);
            // dim track
            using var track = new System.Drawing.Pen(Color.FromArgb(30, 200, 170, 110), 3f);
            g.DrawArc(track, r, 0, 360);
            // bright arc
            using var arc = new System.Drawing.Pen(Color.FromArgb(180, 200, 170, 110), 3f);
            arc.StartCap = arc.EndCap = System.Drawing.Drawing2D.LineCap.Round;
            g.DrawArc(arc, r, _angle, 90);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _t.Dispose();
            base.Dispose(disposing);
        }
    }
}
