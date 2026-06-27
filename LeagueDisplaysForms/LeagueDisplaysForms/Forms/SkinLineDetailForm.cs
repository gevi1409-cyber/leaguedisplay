using LeagueDisplaysForms.Controls;
using LeagueDisplaysForms.Models;
using LeagueDisplaysForms.Services;

namespace LeagueDisplaysForms.Forms;

/// <summary>Shows all skins in a skin line. User selects which ones to add to screensaver.</summary>
public class SkinLineDetailForm : Form
{
    readonly SkinLine          _skinLine;
    readonly Collection        _col;
    readonly DataDragonService _ddragon;
    readonly List<SkinCard>    _cards = new();
    Label _lblCount = null!;

    public SkinLineDetailForm(SkinLine skinLine, Collection col, DataDragonService ddragon)
    {
        _skinLine = skinLine;
        _col      = col;
        _ddragon  = ddragon;

        Text          = $"{skinLine.Name.ToUpper()}  —  {skinLine.Skins.Count} SKINS";
        Size          = new Size(900, 700);
        MinimumSize   = new Size(640, 500);
        BackColor     = Color.FromArgb(5, 10, 18);
        ForeColor     = Color.FromArgb(200, 170, 110);
        StartPosition = FormStartPosition.CenterParent;
        BuildUI();
    }

    void BuildUI()
    {
        // ── Header ────────────────────────────────────────────────────────
        var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.FromArgb(10, 18, 30) };
        var lblTitle = new Label
        {
            Text = Text, Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = Color.FromArgb(200, 170, 110), AutoSize = true, Location = new Point(16, 14)
        };
        _lblCount = new Label
        {
            Text = "", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(90, 74, 48),
            AutoSize = true, Location = new Point(500, 20)
        };
        var btnAll  = HeaderBtn("Todos",   650); btnAll.Click  += (s, e) => SetAll(true);
        var btnNone = HeaderBtn("Ninguno", 720); btnNone.Click += (s, e) => SetAll(false);
        header.Controls.AddRange(new Control[] { lblTitle, _lblCount, btnAll, btnNone });

        // ── Skin grid ─────────────────────────────────────────────────────
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true,
            BackColor = Color.FromArgb(5, 10, 18),
            Padding = new Padding(10), WrapContents = true
        };

        // ── Footer ────────────────────────────────────────────────────────
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Color.FromArgb(10, 18, 30) };
        var btnApply  = FooterBtn("✓  Agregar al screensaver", 220, true);
        var btnCancel = FooterBtn("Cancelar", 450, false);
        btnApply.Click  += (s, e) => Apply();
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        footer.Controls.AddRange(new Control[] { btnApply, btnCancel });

        Controls.AddRange(new Control[] { flow, header, footer });
        Shown += async (s, e) => await LoadAsync(flow);
    }

    async Task LoadAsync(FlowLayoutPanel flow)
    {
        flow.SuspendLayout();
        foreach (var skin in _skinLine.Skins)
        {
            bool sel  = _col.IncludeAll || _col.ContainsSkin(skin.ChampKey, skin.Num);
            var  card = new SkinCard(skin, sel) { Margin = new Padding(5) };
            card.SelectionToggled += _ => UpdateCount();
            _cards.Add(card);
            flow.Controls.Add(card);
        }
        flow.ResumeLayout();
        UpdateCount();

        await Task.WhenAll(_cards.Select(c => c.LoadThumbnailAsync(_ddragon)));
    }

    void SetAll(bool v) { foreach (var c in _cards) c.Selected = v; UpdateCount(); }

    void UpdateCount()
    {
        int n = _cards.Count(c => c.Selected);
        if (_lblCount != null) _lblCount.Text = $"{n} / {_cards.Count} seleccionados";
    }

    void Apply()
    {
        _col.IncludeAll = false;
        // Remove existing entries for skins in this skin line, then add selected ones
        foreach (var skin in _skinLine.Skins)
            _col.RemoveSkin(skin.ChampKey, skin.Num);
        foreach (var card in _cards.Where(c => c.Selected))
            _col.AddSkin(card.Skin.ChampKey, card.Skin.Num);
        DialogResult = DialogResult.OK;
        Close();
    }

    Button HeaderBtn(string t, int x) =>
        new Button
        {
            Text = t, Size = new Size(60, 28), Location = new Point(x, 14),
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(14, 24, 38),
            ForeColor = Color.FromArgb(200, 170, 110), Cursor = Cursors.Hand
        };

    Button FooterBtn(string t, int x, bool primary) =>
        new Button
        {
            Text = t, Size = new Size(primary ? 200 : 100, 38), Location = new Point(x, 10),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Color.FromArgb(20, 38, 58) : Color.FromArgb(12, 20, 32),
            ForeColor = Color.FromArgb(200, 170, 110),
            Font = new Font("Segoe UI", primary ? 10f : 9f, primary ? FontStyle.Bold : FontStyle.Regular),
            Cursor = Cursors.Hand
        };
}
