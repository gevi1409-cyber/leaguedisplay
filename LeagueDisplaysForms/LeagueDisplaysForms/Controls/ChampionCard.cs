using LeagueDisplaysForms.Models;
using LeagueDisplaysForms.Services;
using System.Drawing.Drawing2D;

namespace LeagueDisplaysForms.Controls;

public class ChampionCard : UserControl
{
    public Champion Champion     { get; }
    public string   ChampionName => Champion.Name;

    public event Action<ChampionCard>? SelectionChanged;
    public event Action<ChampionCard>? SkinPickerRequested;

    bool _selected;
    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    Image? _thumb;

    // Colors
    static readonly Color BG_NORMAL   = Color.FromArgb(14, 24, 38);
    static readonly Color BG_SELECTED = Color.FromArgb(22, 38, 60);
    static readonly Color GOLD        = Color.FromArgb(200, 170, 110);
    static readonly Color GOLD_DIM    = Color.FromArgb(90, 74, 48);
    static readonly Color BORDER_SEL  = Color.FromArgb(160, 130, 60);
    static readonly Color BORDER_NORM = Color.FromArgb(28, 42, 58);
    static readonly Color OVERLAY_SEL = Color.FromArgb(55, 200, 170, 110);
    static readonly Color NAME_BG     = Color.FromArgb(215, 3, 8, 16);

    public ChampionCard(Champion champ)
    {
        Champion       = champ;
        Size           = new Size(220, 330);
        Cursor         = Cursors.Hand;
        DoubleBuffered = true;

        // Right-click menu
        var cm = new ContextMenuStrip();
        cm.Renderer = new DarkMenuRenderer();
        cm.Items.Add("Ver skins del campeón", null, (s, e) => SkinPickerRequested?.Invoke(this));
        cm.Items.Add(new ToolStripSeparator());
        cm.Items.Add("Seleccionar",   null, (s, e) => { Selected = true;  SelectionChanged?.Invoke(this); });
        cm.Items.Add("Deseleccionar", null, (s, e) => { Selected = false; SelectionChanged?.Invoke(this); });
        ContextMenuStrip = cm;

        // Left click → open skin picker
        Click += (s, e) => SkinPickerRequested?.Invoke(this);
    }

    public async Task LoadThumbnailAsync(DataDragonService ddragon)
    {
        // Only fetch the default skin thumbnail — skins are loaded lazily on first open of skin picker
        var img = await ddragon.GetThumbnailAsync(Champion.Key, 0);
        if (img != null)
        {
            _thumb = img;
            if (IsHandleCreated) Invoke(Invalidate);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode      = SmoothingMode.AntiAlias;
        g.InterpolationMode  = InterpolationMode.HighQualityBicubic;
        g.CompositingQuality = CompositingQuality.HighQuality;

        const int NAME_H = 52;          // fixed name bar height in pixels
        int imgH = Height - NAME_H;     // image fills everything above name bar

        // ── Background ────────────────────────────────────────────────────
        g.FillRectangle(new SolidBrush(_selected ? BG_SELECTED : BG_NORMAL), ClientRectangle);

        // ── Thumbnail: scale to fill width, show top of portrait art ─────
        if (_thumb != null)
        {
            // Loading art is portrait (308×560). Scale so width fills card width,
            // then show the top portion (champion head/upper body).
            float scaleW = (float)Width / _thumb.Width;
            float srcH   = imgH / scaleW;
            srcH = Math.Min(srcH, _thumb.Height);

            g.DrawImage(_thumb, new Rectangle(0, 0, Width, imgH),
                0, 0, _thumb.Width, srcH, GraphicsUnit.Pixel);
        }
        else
        {
            using var shimmer = new LinearGradientBrush(
                new Rectangle(0, 0, Width, imgH),
                Color.FromArgb(14, 22, 34), Color.FromArgb(20, 32, 50),
                LinearGradientMode.ForwardDiagonal);
            g.FillRectangle(shimmer, 0, 0, Width, imgH);
        }

        // ── Selection overlay ─────────────────────────────────────────────
        if (_selected)
        {
            g.FillRectangle(new SolidBrush(OVERLAY_SEL), 0, 0, Width, imgH);
            // Checkmark circle (top-right corner)
            g.FillEllipse(new SolidBrush(Color.FromArgb(210, 16, 28, 42)), Width - 34, 8, 26, 26);
            g.DrawEllipse(new Pen(BORDER_SEL, 1.5f), Width - 34, 8, 26, 26);
            g.DrawString("✓", new Font("Segoe UI", 12f, FontStyle.Bold),
                new SolidBrush(GOLD), Width - 32f, 10f);
        }

        // ── Skin count badge (top-left) ───────────────────────────────────
        if (Champion.Skins.Count > 1)
        {
            string badge = $"  {Champion.Skins.Count} skins";
            var badgeRect = new RectangleF(4, 4, 66, 19);
            g.FillRectangle(new SolidBrush(Color.FromArgb(180, 3, 8, 16)), badgeRect);
            g.DrawString(badge, new Font("Segoe UI", 8f),
                new SolidBrush(GOLD_DIM), badgeRect.X + 1, badgeRect.Y + 2);
        }

        // ── Name bar with gradient bleed ──────────────────────────────────
        using var nameGrad = new LinearGradientBrush(
            new Rectangle(0, imgH - 16, Width, 16),
            Color.Transparent, NAME_BG, LinearGradientMode.Vertical);
        g.FillRectangle(nameGrad, 0, imgH - 16, Width, 16);
        g.FillRectangle(new SolidBrush(NAME_BG), 0, imgH, Width, NAME_H);

        g.DrawString(Champion.Name,
            new Font("Segoe UI", 10.5f, FontStyle.Bold),
            new SolidBrush(_selected ? GOLD : Color.FromArgb(180, 150, 90)),
            new RectangleF(10, imgH + (NAME_H - 22) / 2f, Width - 20, 26),
            new StringFormat
            {
                Trimming    = StringTrimming.EllipsisCharacter,
                Alignment   = StringAlignment.Near,
                FormatFlags = StringFormatFlags.NoWrap
            });

        // ── Border ────────────────────────────────────────────────────────
        using var pen = new Pen(_selected ? BORDER_SEL : BORDER_NORM, _selected ? 1.5f : 1f);
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}

// Dark context menu renderer
class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColorTable()) { }
}
class DarkColorTable : ProfessionalColorTable
{
    public override Color MenuItemSelected         => Color.FromArgb(25, 40, 60);
    public override Color MenuItemBorder           => Color.FromArgb(50, 65, 85);
    public override Color MenuBorder               => Color.FromArgb(30, 45, 65);
    public override Color ToolStripDropDownBackground => Color.FromArgb(10, 18, 28);
    public override Color ImageMarginGradientBegin => Color.FromArgb(10, 18, 28);
    public override Color ImageMarginGradientMiddle=> Color.FromArgb(10, 18, 28);
    public override Color ImageMarginGradientEnd   => Color.FromArgb(10, 18, 28);
}
