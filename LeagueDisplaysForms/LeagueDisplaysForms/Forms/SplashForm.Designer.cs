namespace LeagueDisplaysForms.Forms;

partial class SplashForm
{
    private System.ComponentModel.IContainer components = null;
    protected override void Dispose(bool disposing) { if (disposing && components != null) components.Dispose(); base.Dispose(disposing); }

    void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        // ── Form ──────────────────────────────────────────────────────────
        Text            = "League Displays";
        Size            = new Size(560, 320);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition   = FormStartPosition.CenterScreen;
        BackColor       = Color.FromArgb(5, 10, 18);
        ForeColor       = Color.FromArgb(200, 170, 110);

        // ── Title ─────────────────────────────────────────────────────────
        lblTitle = new Label
        {
            Text      = "LEAGUE",
            Font      = new Font("Segoe UI", 40f, FontStyle.Bold),
            ForeColor = Color.FromArgb(200, 170, 110),
            AutoSize  = true,
            Location  = new Point(0, 80),
        };
        lblTitle.Left = (560 - lblTitle.PreferredWidth) / 2;

        lblSub = new Label
        {
            Text      = "DISPLAYS",
            Font      = new Font("Segoe UI", 16f, FontStyle.Regular),
            ForeColor = Color.FromArgb(138, 114, 72),
            AutoSize  = true,
            Location  = new Point(0, 130),
        };
        lblSub.Left = (560 - lblSub.PreferredWidth) / 2;

        // ── Divider ───────────────────────────────────────────────────────
        pnlDivider = new Panel
        {
            Size      = new Size(200, 1),
            BackColor = Color.FromArgb(200, 170, 110),
            Location  = new Point(180, 168),
        };

        // ── Progress bar track ────────────────────────────────────────────
        pnlProgress = new Panel
        {
            Size      = new Size(300, 2),
            BackColor = Color.FromArgb(30, 45, 61),
            Location  = new Point(130, 198),
        };

        pnlBar = new Panel
        {
            Size      = new Size(0, 2),
            BackColor = Color.FromArgb(200, 170, 110),
            Location  = new Point(0, 0),
        };
        pnlProgress.Controls.Add(pnlBar);

        // ── Status ────────────────────────────────────────────────────────
        lblStatus = new Label
        {
            Text      = "Inicializando...",
            Font      = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(90, 74, 48),
            AutoSize  = true,
            Location  = new Point(0, 214),
        };
        lblStatus.Left = (560 - lblStatus.PreferredWidth) / 2;

        // ── Version ───────────────────────────────────────────────────────
        lblVer = new Label
        {
            Text      = "v2.0.0",
            Font      = new Font("Segoe UI", 8f),
            ForeColor = Color.FromArgb(42, 58, 74),
            AutoSize  = true,
            Location  = new Point(520, 296),
            Anchor    = AnchorStyles.Bottom | AnchorStyles.Right,
        };

        Controls.AddRange(new Control[] { lblTitle, lblSub, pnlDivider, pnlProgress, lblStatus, lblVer });
    }

    Label  lblTitle = null!;
    Label  lblSub   = null!;
    Panel  pnlDivider = null!;
    Panel  pnlProgress = null!;
    Panel  pnlBar   = null!;
    Label  lblStatus = null!;
    Label  lblVer   = null!;
}
