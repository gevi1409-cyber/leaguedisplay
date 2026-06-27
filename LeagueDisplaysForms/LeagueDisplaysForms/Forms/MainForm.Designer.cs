#nullable enable
namespace LeagueDisplaysForms.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;
    protected override void Dispose(bool disposing) { if (disposing && components != null) components.Dispose(); base.Dispose(disposing); }

    void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        SuspendLayout();

        // ── Form ──────────────────────────────────────────────────────────
        Text          = "League Displays";
        Size          = new Size(1280, 820);
        MinimumSize   = new Size(960, 660);
        BackColor     = Color.FromArgb(5, 10, 18);
        ForeColor     = Color.FromArgb(200, 170, 110);
        Font          = new Font("Segoe UI", 10f);
        StartPosition = FormStartPosition.CenterScreen;

        // ── Header (60px) ─────────────────────────────────────────────────
        pnlHeader = new Panel
        {
            Dock = DockStyle.Top, Height = 60,
            BackColor = Color.FromArgb(8, 14, 24),
            Padding   = new Padding(16, 0, 16, 0),
        };

        lblAppTitle = new Label
        {
            Text = "⬡ LEAGUE DISPLAYS",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = Color.FromArgb(200, 170, 110),
            AutoSize = true, Location = new Point(16, 18),
        };

        // Nav buttons — 120px wide, spaced 8px apart
        btnNavNovedades      = NavBtn("NOVEDADES",      220);
        btnNavCampeones      = NavBtn("CAMPEONES",      348);
        btnNavColecciones    = NavBtn("COLECCIONES",    476);
        btnNavSeleccionados  = NavBtn("ELEGIDOS",       604);
        btnNavFondos         = NavBtn("FONDOS",         732);

        // Settings toggle button
        btnToggleSettings = new Button
        {
            Text = "⚙  Configurar",
            Size = new Size(120, 30), Anchor = AnchorStyles.Right | AnchorStyles.Top,
            Location = new Point(1128, 15),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(12, 20, 32),
            ForeColor = Color.FromArgb(90, 74, 48),
            Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9f),
        };
        btnToggleSettings.FlatAppearance.BorderColor = Color.FromArgb(30, 45, 61);

        pnlHeader.Controls.AddRange(new Control[]
        {
            lblAppTitle, btnNavNovedades, btnNavCampeones, btnNavColecciones, btnNavSeleccionados, btnNavFondos, btnToggleSettings
        });

        // ── Search bar (40px — only shown in CAMPEONES & NOVEDADES) ───────
        pnlSearch = new Panel
        {
            Dock = DockStyle.Top, Height = 40,
            BackColor = Color.FromArgb(10, 18, 28), Padding = new Padding(10, 6, 10, 6),
        };
        txtSearch = new TextBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(12, 24, 38), ForeColor = Color.FromArgb(200, 170, 110),
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10f),
        };
        cmbFilter = new ComboBox
        {
            Dock = DockStyle.Right, Width = 140,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(12, 24, 38), ForeColor = Color.FromArgb(200, 170, 110),
            FlatStyle = FlatStyle.Flat,
        };
        cmbFilter.Items.AddRange(new object[] { "Todos", "Seleccionados", "No seleccionados" });
        cmbFilter.SelectedIndex = 0;
        pnlSearch.Controls.Add(txtSearch);
        pnlSearch.Controls.Add(cmbFilter);

        // ── Status bar (44px) ─────────────────────────────────────────────
        pnlStatus = new Panel
        {
            Dock = DockStyle.Bottom, Height = 44,
            BackColor = Color.FromArgb(8, 14, 24),
            Padding   = new Padding(12, 0, 8, 0),
        };
        lblStatus = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(80, 66, 42), Font = new Font("Segoe UI", 9f),
        };
        lblPatch = new Label
        {
            Text = "", Dock = DockStyle.Right, Width = 130, TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(50, 42, 26), Font = new Font("Segoe UI", 8.5f),
        };
        lblSaveStatus = new Label
        {
            Text = "", Dock = DockStyle.Right, Width = 220, TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(138, 114, 72), Font = new Font("Segoe UI", 9f),
        };
        btnSave = new Button
        {
            Text = "💾  Guardar", Dock = DockStyle.Right, Width = 110,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(16, 28, 44),
            ForeColor = Color.FromArgb(200, 170, 110), Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand,
        };
        btnSave.FlatAppearance.BorderColor = Color.FromArgb(80, 66, 42);
        btnTest = new Button
        {
            Text = "▶  Test", Dock = DockStyle.Right, Width = 80,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(8, 14, 24),
            ForeColor = Color.FromArgb(160, 130, 80), Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand,
        };
        btnTest.FlatAppearance.BorderColor = Color.FromArgb(40, 32, 18);
        btnWallpaper = new Button
        {
            Text = "🖼  Fondo ahora", Dock = DockStyle.Right, Width = 120,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(8, 14, 24),
            ForeColor = Color.FromArgb(130, 105, 60), Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand,
        };
        btnWallpaper.FlatAppearance.BorderColor = Color.FromArgb(40, 32, 18);
        pnlStatus.Controls.AddRange(new Control[] { lblStatus, lblSaveStatus, btnSave, btnTest, btnWallpaper, lblPatch });

        // ── Settings panel (right, collapsible) ───────────────────────────
        pnlSettings = new Panel
        {
            Dock = DockStyle.Right, Width = 295,
            BackColor = Color.FromArgb(10, 18, 30),
            Visible = false, Padding = new Padding(14),
        };

        // ── Main content area ─────────────────────────────────────────────
        pnlContent = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(5, 10, 18) };

        // 3 content panels (swap visibility to switch tabs)
        pnlNovedades = new Panel
        {
            Dock = DockStyle.Fill, BackColor = Color.FromArgb(5, 10, 18), Visible = false
        };
        pnlCampeones = new Panel
        {
            Dock = DockStyle.Fill, BackColor = Color.FromArgb(5, 10, 18), Visible = true
        };
        pnlColecciones = new Panel
        {
            Dock = DockStyle.Fill, BackColor = Color.FromArgb(5, 10, 18), Visible = false
        };

        flowChamps = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true,
            BackColor = Color.FromArgb(5, 10, 18),
            WrapContents = true, FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(8),
        };
        pnlCampeones.Controls.Add(flowChamps);

        pnlSeleccionados = new Panel
        {
            Dock = DockStyle.Fill, BackColor = Color.FromArgb(5, 10, 18), Visible = false
        };
        pnlFondos = new Panel
        {
            Dock = DockStyle.Fill, BackColor = Color.FromArgb(5, 10, 18), Visible = false
        };

        pnlContent.Controls.AddRange(new Control[] { pnlNovedades, pnlCampeones, pnlColecciones, pnlSeleccionados, pnlFondos });

        // ── System tray ───────────────────────────────────────────────────
        trayIcon = new NotifyIcon(components) { Text = "League Displays", Visible = false };
        trayMenu = new ContextMenuStrip(components);
        trayMenu.Items.Add("Abrir configurador", null,
            (s, e) => { Show(); BringToFront(); WindowState = FormWindowState.Normal; });
        trayMenu.Items.Add("Siguiente fondo", null, (s, e) => TrayNextWallpaper());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Salir", null, (s, e) => { _forceClose = true; Close(); });
        trayIcon.ContextMenuStrip = trayMenu;
        trayIcon.DoubleClick += (s, e) => { Show(); BringToFront(); WindowState = FormWindowState.Normal; };

        // ── Wire up ───────────────────────────────────────────────────────
        // Order matters for DockStyle: last in AddRange = highest z-order = docks last
        // Fill goes first, Right/Left go after Fill, then Top (last Top = topmost visually)
        Controls.AddRange(new Control[]
        {
            pnlContent,    // Fill
            pnlSettings,   // Right
            pnlSearch,     // Top (below header)
            pnlHeader,     // Top (topmost) — added last among Tops
            pnlStatus,     // Bottom
        });

        ResumeLayout(false);
    }

    Button NavBtn(string text, int x)
    {
        var b = new Button
        {
            Text = text, Size = new Size(120, 30), Location = new Point(x, 15),
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(8, 14, 24),
            ForeColor = Color.FromArgb(90, 74, 48),
            Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(8, 14, 24);
        return b;
    }

    // ── Control declarations ──────────────────────────────────────────────
    Panel            pnlHeader         = null!;
    Label            lblAppTitle        = null!;
    Button           btnNavNovedades     = null!;
    Button           btnNavCampeones     = null!;
    Button           btnNavColecciones   = null!;
    Button           btnNavSeleccionados = null!;
    Button           btnNavFondos        = null!;
    Button           btnToggleSettings   = null!;
    Panel            pnlSearch          = null!;
    TextBox          txtSearch          = null!;
    ComboBox         cmbFilter          = null!;
    Panel            pnlStatus          = null!;
    Label            lblStatus          = null!;
    Label            lblPatch           = null!;
    Label            lblSaveStatus      = null!;
    Button           btnSave            = null!;
    Button           btnTest            = null!;
    Button           btnWallpaper       = null!;
    Panel            pnlSettings        = null!;
    Panel            pnlContent         = null!;
    Panel            pnlNovedades       = null!;
    Panel            pnlCampeones       = null!;
    Panel            pnlColecciones      = null!;
    Panel            pnlSeleccionados    = null!;
    Panel            pnlFondos           = null!;
    FlowLayoutPanel  flowChamps          = null!;
    NotifyIcon       trayIcon           = null!;
    ContextMenuStrip trayMenu           = null!;
}
