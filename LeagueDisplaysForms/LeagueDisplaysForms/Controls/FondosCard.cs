using LeagueDisplaysForms.Services;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace LeagueDisplaysForms.Controls;

/// <summary>
/// Card for FONDOS ANIMADOS tab.
/// • Click on the ▶ circle  → PreviewRequested  (opens video dialog)
/// • Click anywhere else    → SelectionToggled  (adds/removes from screensaver collection)
/// Selected cards appear in the screensaver with their animated splash art.
/// </summary>
public class FondosCard : UserControl
{
    public string ChampKey  { get; }
    public int    SkinNum   { get; }
    public string VideoUrl  { get; }
    public string ChampName { get; }
    public string SkinTitle { get; }

    Image? _thumb;
    bool   _hovered;

    bool _selected;
    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    public event Action<FondosCard>? PreviewRequested;
    public event Action<FondosCard>? SelectionToggled;

    static readonly Color GOLD       = Color.FromArgb(200, 170, 110);
    static readonly Color BG         = Color.FromArgb(14, 24, 38);
    static readonly Color BG_SEL     = Color.FromArgb(20, 36, 58);
    static readonly Color BORDER_SEL = Color.FromArgb(160, 130, 60);

    const int OVERLAY_H = 84;

    public FondosCard(string champKey, int skinNum, string videoUrl,
                      string champName, string skinTitle, bool initiallySelected = false)
    {
        ChampKey  = champKey;
        SkinNum   = skinNum;
        VideoUrl  = videoUrl;
        ChampName = champName;
        SkinTitle = skinTitle;
        _selected = initiallySelected;

        Size           = new Size(255, 335);
        Cursor         = Cursors.Hand;
        DoubleBuffered = true;

        MouseEnter += (s, e) => { _hovered = true;  Invalidate(); };
        MouseLeave += (s, e) => { _hovered = false; Invalidate(); };

        // Route clicks: ▶ zone → preview, everywhere else → selection toggle
        MouseClick += OnCardMouseClick;
    }

    void OnCardMouseClick(object? s, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        if (PlayButtonRect().Contains(e.Location))
            PreviewRequested?.Invoke(this);
        else
        {
            _selected = !_selected;
            Invalidate();
            SelectionToggled?.Invoke(this);
        }
    }

    /// <summary>Hit-test rectangle for the ▶ play circle (with generous padding).</summary>
    Rectangle PlayButtonRect()
    {
        int playSize = 46;
        int cx = Width / 2;
        int cy = (Height - OVERLAY_H) / 2;
        int pad = 12;
        return new Rectangle(cx - playSize / 2 - pad, cy - playSize / 2 - pad,
                             playSize + pad * 2, playSize + pad * 2);
    }

    public async Task LoadThumbnailAsync(DataDragonService ddragon)
    {
        var img = await ddragon.GetThumbnailAsync(ChampKey, SkinNum);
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

        var cardRect = new Rectangle(0, 0, Width, Height);

        // ── Background ────────────────────────────────────────────────────────
        g.FillRectangle(new SolidBrush(_selected ? BG_SEL : BG), cardRect);

        // ── Cover image: scale-to-fill-width, anchor top ─────────────────────
        if (_thumb != null)
        {
            float scaleW = (float)Width / _thumb.Width;
            float srcH   = Height / scaleW;
            srcH = Math.Min(srcH, _thumb.Height);
            var srcRect = new RectangleF(0, 0, _thumb.Width, srcH);
            var dstRect = new Rectangle(0, 0, Width, Height);

            if (_hovered || _selected)
            {
                float b  = _selected ? 1.1f : 1.18f;
                float bc = 0.04f;
                var cm = new ColorMatrix(new[]
                {
                    new[]{ b,  0,  0,  0, 0 },
                    new[]{ 0,  b,  0,  0, 0 },
                    new[]{ 0,  0,  b,  0, 0 },
                    new[]{ 0,  0,  0, 1f, 0 },
                    new[]{ bc, bc, 0,  0, 1f}
                });
                using var ia = new ImageAttributes();
                ia.SetColorMatrix(cm);
                g.DrawImage(_thumb, dstRect,
                    srcRect.X, srcRect.Y, srcRect.Width, srcRect.Height,
                    GraphicsUnit.Pixel, ia);
            }
            else
            {
                g.DrawImage(_thumb, dstRect,
                    srcRect.X, srcRect.Y, srcRect.Width, srcRect.Height,
                    GraphicsUnit.Pixel);
            }
        }
        else
        {
            using var shimmer = new LinearGradientBrush(cardRect,
                Color.FromArgb(16, 26, 42), Color.FromArgb(24, 40, 60),
                LinearGradientMode.ForwardDiagonal);
            g.FillRectangle(shimmer, cardRect);
        }

        // ── Selection overlay tint ────────────────────────────────────────────
        if (_selected)
            g.FillRectangle(new SolidBrush(Color.FromArgb(40, 200, 170, 110)), 0, 0, Width, Height);

        // ── Play button (centered above text overlay) ─────────────────────────
        int playSize = _hovered ? 56 : 46;
        int cx = Width / 2;
        int cy = (Height - OVERLAY_H) / 2;
        int px = cx - playSize / 2;
        int py = cy - playSize / 2;

        using var playBg = new SolidBrush(Color.FromArgb(_hovered ? 210 : 150, 0, 0, 0));
        g.FillEllipse(playBg, px, py, playSize, playSize);

        var playBorderColor = _selected
            ? Color.FromArgb(_hovered ? 255 : 200, 200, 170, 110)
            : Color.FromArgb(_hovered ? 230 : 160, 200, 170, 110);
        using var playBorder = new Pen(playBorderColor, _hovered ? 2.5f : 1.5f);
        g.DrawEllipse(playBorder, px, py, playSize, playSize);

        using var playFont  = new Font("Segoe UI", _hovered ? 17f : 14f);
        using var playBrush = new SolidBrush(Color.FromArgb(_hovered ? 255 : 200, 200, 170, 110));
        var pf = new StringFormat { Alignment = StringAlignment.Center,
                                    LineAlignment = StringAlignment.Center };
        g.DrawString("▶", playFont, playBrush,
            new RectangleF(px + 3, py, playSize, playSize), pf);

        // ── Checkmark (top-right) when selected ───────────────────────────────
        if (_selected)
        {
            g.FillEllipse(new SolidBrush(Color.FromArgb(210, 16, 28, 42)), Width - 32, 8, 24, 24);
            g.DrawEllipse(new Pen(BORDER_SEL, 1.5f), Width - 32, 8, 24, 24);
            g.DrawString("✓", new Font("Segoe UI", 11f, FontStyle.Bold),
                new SolidBrush(GOLD), Width - 30f, 10f);
        }

        // ── Bottom gradient overlay ───────────────────────────────────────────
        using var fadeGrad = new LinearGradientBrush(
            new Rectangle(0, Height - OVERLAY_H - 20, Width, OVERLAY_H + 20),
            Color.Transparent, Color.FromArgb(240, 3, 8, 18),
            LinearGradientMode.Vertical);
        g.FillRectangle(fadeGrad, 0, Height - OVERLAY_H - 20, Width, OVERLAY_H + 20);
        g.FillRectangle(new SolidBrush(Color.FromArgb(200, 3, 8, 18)),
            0, Height - OVERLAY_H, Width, OVERLAY_H);

        // ── Champion name ─────────────────────────────────────────────────────
        int nameY = Height - OVERLAY_H + 10;
        using var champBrush = new SolidBrush(Color.FromArgb(140, 200, 170, 110));
        g.DrawString(ChampName.ToUpper(),
            new Font("Segoe UI", 7.5f, FontStyle.Bold), champBrush,
            new RectangleF(10, nameY, Width - 20, 16),
            new StringFormat { Trimming = StringTrimming.EllipsisCharacter,
                               FormatFlags = StringFormatFlags.NoWrap });

        // ── Skin name ─────────────────────────────────────────────────────────
        using var nameBrush = new SolidBrush(_selected ? GOLD : (_hovered ? Color.White : GOLD));
        g.DrawString(SkinTitle,
            new Font("Segoe UI", 11f, FontStyle.Bold), nameBrush,
            new RectangleF(10, nameY + 20, Width - 44, 34),
            new StringFormat { Trimming = StringTrimming.EllipsisCharacter,
                               FormatFlags = StringFormatFlags.NoWrap });

        // ── "ANIMADO" badge (top-left) ────────────────────────────────────────
        using var badgeBg    = new SolidBrush(Color.FromArgb(170, 2, 36, 72));
        using var badgeFont  = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using var badgeBrush = new SolidBrush(Color.FromArgb(200, 90, 160, 230));
        g.FillRectangle(badgeBg, 6, 6, 72, 18);
        g.DrawString("▶  ANIMADO", badgeFont, badgeBrush, new RectangleF(8, 8, 70, 15));

        // ── Border ────────────────────────────────────────────────────────────
        var borderColor = _selected
            ? Color.FromArgb(200, 200, 170, 110)
            : (_hovered ? Color.FromArgb(180, 200, 170, 110) : Color.FromArgb(32, 50, 68));
        using var pen = new Pen(borderColor, (_selected || _hovered) ? 2f : 1f);
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}
