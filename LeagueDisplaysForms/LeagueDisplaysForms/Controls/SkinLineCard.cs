using LeagueDisplaysForms.Models;
using LeagueDisplaysForms.Services;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace LeagueDisplaysForms.Controls;

/// <summary>Card showing a skin line (e.g. Star Guardian) — used in COLECCIONES tab.</summary>
public class SkinLineCard : UserControl
{
    public SkinLine SkinLine { get; }

    Image? _cover;
    bool   _hovered;

    public event Action<SkinLineCard>? Clicked;

    static readonly Color GOLD     = Color.FromArgb(200, 170, 110);
    static readonly Color BG       = Color.FromArgb(14, 24, 38);

    const int CARD_W   = 255;
    const int CARD_H   = 335;
    const int OVERLAY_H = 82;   // gradient + text area at bottom

    public SkinLineCard(SkinLine skinLine)
    {
        SkinLine       = skinLine;
        Size           = new Size(CARD_W, CARD_H);
        Cursor         = Cursors.Hand;
        DoubleBuffered = true;

        Click      += (s, e) => Clicked?.Invoke(this);
        MouseEnter += (s, e) => { _hovered = true;  Invalidate(); };
        MouseLeave += (s, e) => { _hovered = false; Invalidate(); };
    }

    // ── Load only the cover skin (first in collection) ────────────────────────
    public async Task LoadThumbnailsAsync(DataDragonService ddragon)
    {
        if (SkinLine.Skins.Count == 0) return;
        var skin = SkinLine.Skins[0];
        _cover = await ddragon.GetThumbnailAsync(skin.ChampKey, skin.Num);
        if (IsHandleCreated) Invoke(Invalidate);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode      = SmoothingMode.AntiAlias;
        g.InterpolationMode  = InterpolationMode.HighQualityBicubic;
        g.CompositingQuality = CompositingQuality.HighQuality;

        var cardRect = new Rectangle(0, 0, Width, Height);

        // ── Dark background fallback ──────────────────────────────────────────
        g.FillRectangle(new SolidBrush(BG), cardRect);

        // ── Cover image: fill card width, anchor to top of art ────────────────
        //    Loading arts are portrait (308×560).  We scale so the width fills
        //    the card, then show the top portion (champion head/body).
        if (_cover != null)
        {
            float scaleW = (float)Width / _cover.Width;   // e.g. 255/308 ≈ 0.828
            float srcH   = Height / scaleW;               // source rows needed to fill card
            srcH = Math.Min(srcH, _cover.Height);

            var srcRect = new RectangleF(0, 0, _cover.Width, srcH);
            var dstRect = new Rectangle(0, 0, Width, Height);

            if (_hovered)
            {
                float b  = 1.18f;                         // brightness multiplier
                float bc = 0.05f;                         // slight warm tint
                var   cm = new ColorMatrix(new[]
                {
                    new[]{ b,  0,  0,  0, 0 },
                    new[]{ 0,  b,  0,  0, 0 },
                    new[]{ 0,  0,  b,  0, 0 },
                    new[]{ 0,  0,  0, 1f, 0 },
                    new[]{ bc, bc, 0,  0, 1f}
                });
                using var ia = new ImageAttributes();
                ia.SetColorMatrix(cm);
                g.DrawImage(_cover, dstRect,
                    srcRect.X, srcRect.Y, srcRect.Width, srcRect.Height,
                    GraphicsUnit.Pixel, ia);
            }
            else
            {
                g.DrawImage(_cover, dstRect,
                    srcRect.X, srcRect.Y, srcRect.Width, srcRect.Height,
                    GraphicsUnit.Pixel);
            }
        }
        else
        {
            // Loading placeholder
            using var shimmer = new LinearGradientBrush(cardRect,
                Color.FromArgb(16, 26, 42), Color.FromArgb(24, 40, 60),
                LinearGradientMode.ForwardDiagonal);
            g.FillRectangle(shimmer, cardRect);
        }

        // ── Bottom gradient overlay for text legibility ───────────────────────
        using var fadeGrad = new LinearGradientBrush(
            new Rectangle(0, Height - OVERLAY_H - 20, Width, OVERLAY_H + 20),
            Color.Transparent, Color.FromArgb(240, 3, 8, 18),
            LinearGradientMode.Vertical);
        g.FillRectangle(fadeGrad, 0, Height - OVERLAY_H - 20, Width, OVERLAY_H + 20);

        // Extra solid strip at very bottom so text is always readable
        g.FillRectangle(new SolidBrush(Color.FromArgb(200, 3, 8, 18)),
            0, Height - OVERLAY_H, Width, OVERLAY_H);

        // ── Name ─────────────────────────────────────────────────────────────
        int nameY = Height - OVERLAY_H + 10;
        using var nameBrush = new SolidBrush(_hovered ? Color.White : GOLD);
        g.DrawString(SkinLine.Name,
            new Font("Segoe UI", 11.5f, FontStyle.Bold), nameBrush,
            new RectangleF(10, nameY, Width - 20, 32),
            new StringFormat
            {
                Trimming    = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            });

        // ── Skin count ────────────────────────────────────────────────────────
        using var countBrush = new SolidBrush(Color.FromArgb(170, 200, 170, 110));
        g.DrawString($"{SkinLine.Skins.Count} skins",
            new Font("Segoe UI", 9f), countBrush,
            new RectangleF(10, nameY + 34, Width - 20, 22),
            new StringFormat { FormatFlags = StringFormatFlags.NoWrap });

        // ── Border ────────────────────────────────────────────────────────────
        var borderColor = _hovered
            ? Color.FromArgb(200, 200, 170, 110)   // gold glow on hover
            : Color.FromArgb(32, 50, 68);           // subtle dark blue normally
        float borderW = _hovered ? 2f : 1f;
        using var pen = new Pen(borderColor, borderW);
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}
