using LeagueDisplaysForms.Models;
using LeagueDisplaysForms.Services;
using System.Drawing.Drawing2D;

namespace LeagueDisplaysForms.Controls;

/// <summary>Card showing a specific skin — used in NOVEDADES and SkinLineDetailForm.</summary>
public class SkinCard : UserControl
{
    public Skin Skin { get; }

    bool _selected;
    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    Image? _thumb;

    public event Action<SkinCard>? SelectionToggled;

    static readonly Color BG_NORMAL   = Color.FromArgb(14, 24, 38);
    static readonly Color BG_SELECTED = Color.FromArgb(22, 38, 60);
    static readonly Color GOLD        = Color.FromArgb(200, 170, 110);
    static readonly Color GOLD_DIM    = Color.FromArgb(90, 74, 48);
    static readonly Color BORDER_SEL  = Color.FromArgb(160, 130, 60);
    static readonly Color BORDER_NORM = Color.FromArgb(28, 42, 58);
    static readonly Color OVERLAY_SEL = Color.FromArgb(55, 200, 170, 110);
    static readonly Color NAME_BG     = Color.FromArgb(220, 3, 8, 16);

    const int CARD_W  = 220;
    const int CARD_H  = 330;
    const int IMG_H   = 280;

    public SkinCard(Skin skin, bool initiallySelected = false)
    {
        Skin     = skin;
        _selected = initiallySelected;
        Size           = new Size(CARD_W, CARD_H);
        Cursor         = Cursors.Hand;
        DoubleBuffered = true;
        Click         += (s, e) => { Selected = !Selected; SelectionToggled?.Invoke(this); };
    }

    public async Task LoadThumbnailAsync(DataDragonService ddragon)
    {
        var img = await ddragon.GetThumbnailAsync(Skin.ChampKey, Skin.Num);
        if (img != null)
        {
            _thumb = img;
            if (IsHandleCreated) Invoke(Invalidate);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g   = e.Graphics;
        g.SmoothingMode      = SmoothingMode.AntiAlias;
        g.InterpolationMode  = InterpolationMode.HighQualityBicubic;
        g.CompositingQuality = CompositingQuality.HighQuality;

        const int NAME_H = 50;          // name bar height (CARD_H - IMG_H = 330 - 280)
        int imgH = Height - NAME_H;     // image fills everything above name bar

        // Background
        g.FillRectangle(new SolidBrush(_selected ? BG_SELECTED : BG_NORMAL), ClientRectangle);

        // Thumbnail: scale to fill width, show top of portrait art
        if (_thumb != null)
        {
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
                Color.FromArgb(14, 22, 34), Color.FromArgb(22, 36, 54),
                LinearGradientMode.ForwardDiagonal);
            g.FillRectangle(shimmer, 0, 0, Width, imgH);
            g.DrawString("⏳", new Font("Segoe UI", 18f), new SolidBrush(Color.FromArgb(40, 60, 80)),
                new RectangleF(0, imgH / 2f - 20, Width, 40),
                new StringFormat { Alignment = StringAlignment.Center });
        }

        // Selection overlay
        if (_selected)
        {
            g.FillRectangle(new SolidBrush(OVERLAY_SEL), 0, 0, Width, imgH);
            g.FillEllipse(new SolidBrush(Color.FromArgb(200, 16, 28, 42)), Width - 32, 8, 24, 24);
            g.DrawEllipse(new Pen(BORDER_SEL, 1.5f), Width - 32, 8, 24, 24);
            g.DrawString("✓", new Font("Segoe UI", 11f, FontStyle.Bold),
                new SolidBrush(GOLD), Width - 30f, 10f);
        }

        // Name gradient bar
        using var nameGrad = new LinearGradientBrush(
            new Rectangle(0, imgH - 12, Width, NAME_H + 12),
            NAME_BG, Color.FromArgb(240, 3, 8, 16),
            LinearGradientMode.Vertical);
        g.FillRectangle(nameGrad, 0, imgH - 12, Width, NAME_H + 12);

        // Champion name (small, dim)
        var champName = Skin.Num == 0
            ? Skin.ChampKey
            : Services.DataDragonService.GetFallbackChampions()
                .FirstOrDefault(c => c.Key == Skin.ChampKey)?.Name ?? Skin.ChampKey;
        g.DrawString(champName.ToUpper(), new Font("Segoe UI", 7f),
            new SolidBrush(GOLD_DIM),
            new RectangleF(6, imgH + 2, Width - 12, 14),
            new StringFormat { Trimming = StringTrimming.EllipsisCharacter, Alignment = StringAlignment.Center });

        // Skin name (prominent)
        g.DrawString(Skin.DisplayName, new Font("Segoe UI", 9f, FontStyle.Bold),
            new SolidBrush(_selected ? GOLD : Color.FromArgb(170, 140, 80)),
            new RectangleF(4, imgH + 16, Width - 8, 28),
            new StringFormat { Trimming = StringTrimming.EllipsisCharacter, Alignment = StringAlignment.Center });

        // Border
        using var pen = new Pen(_selected ? BORDER_SEL : BORDER_NORM, _selected ? 1.5f : 1f);
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}
