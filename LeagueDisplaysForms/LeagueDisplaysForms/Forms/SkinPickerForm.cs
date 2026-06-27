using LeagueDisplaysForms.Models;
using LeagueDisplaysForms.Services;

namespace LeagueDisplaysForms.Forms;

public class SkinPickerForm : Form
{
    public bool AnySelected { get; private set; }

    class SkinState
    {
        public required Skin  Skin     { get; init; }
        public required Panel Card     { get; init; }
        public bool           Selected { get; set; }
    }

    readonly Champion          _champ;
    readonly Collection        _col;
    readonly DataDragonService _ddragon;
    readonly List<SkinState>   _states = new();
    Label                      _lblCount = null!;

    public SkinPickerForm(Champion champ, Collection col, DataDragonService ddragon)
    {
        _champ = champ; _col = col; _ddragon = ddragon;
        Text = $"{champ.Name.ToUpper()}  —  SKINS";
        Size = new Size(820, 640); MinimumSize = new Size(600, 480);
        BackColor = Color.FromArgb(5, 10, 18); ForeColor = Color.FromArgb(200, 170, 110);
        StartPosition = FormStartPosition.CenterParent;
        BuildUI();
    }

    void BuildUI()
    {
        // Header
        var header = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.FromArgb(10, 18, 30) };
        header.Paint += (s, e) =>
        {
            using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                header.ClientRectangle, Color.FromArgb(20, 180, 150, 80), Color.Transparent,
                System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
            e.Graphics.FillRectangle(brush, 0, header.Height - 2, header.Width, 2);
        };
        var lblTitle = new Label { Text = Text, Font = new Font("Segoe UI", 15f, FontStyle.Bold), ForeColor = Color.FromArgb(200, 170, 110), AutoSize = true, Location = new Point(16, 14) };
        _lblCount = new Label { Text = "", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(90, 74, 48), Anchor = AnchorStyles.Right | AnchorStyles.Top, AutoSize = true, Location = new Point(500, 20) };
        var btnAll  = HeaderBtn("Todos", 672);   btnAll.Click  += (s, e) => SetAll(true);
        var btnNone = HeaderBtn("Ninguno", 740); btnNone.Click += (s, e) => SetAll(false);
        header.Controls.AddRange(new Control[] { lblTitle, _lblCount, btnAll, btnNone });

        // Skin flow
        var scroll = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(5, 10, 18), AutoScroll = true };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(5, 10, 18), Padding = new Padding(10), WrapContents = true };
        scroll.Controls.Add(flow);

        // Footer
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.FromArgb(10, 18, 30) };
        var btnOk = FooterBtn("✓  Aplicar", 260, true);  btnOk.Click     += (s, e) => Apply();
        var btnCancel = FooterBtn("Cancelar", 460, false); btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        footer.Controls.AddRange(new Control[] { btnOk, btnCancel });

        Controls.AddRange(new Control[] { flow, header, footer });
        Shown += async (s, e) => await LoadAsync(flow);
    }

    async Task LoadAsync(FlowLayoutPanel flow)
    {
        if (_champ.Skins.Count == 0)
        {
            var skins = await _ddragon.FetchSkinsAsync(_champ.Key);
            _champ.Skins.AddRange(skins);
        }

        flow.SuspendLayout();
        foreach (var skin in _champ.Skins)
        {
            bool sel = _col.IncludeAll || _col.ContainsSkin(skin.ChampKey, skin.Num);
            // Build card first, then state — single object
            var card  = BuildCard(skin);
            var state = new SkinState { Skin = skin, Card = card, Selected = sel };
            WireToggle(card, state);
            _states.Add(state);
            flow.Controls.Add(card);
            RefreshCard(state);
        }
        flow.ResumeLayout();
        UpdateCount();

        await Task.WhenAll(_states.Select(st => LoadThumbAsync(st)));
    }

    Panel BuildCard(Skin skin)
    {
        var card = new Panel { Size = new Size(118, 210), Margin = new Padding(5), Cursor = Cursors.Hand, BackColor = Color.FromArgb(14, 24, 38) };
        var pic  = new PictureBox { Size = new Size(118, 177), Location = new Point(0, 0), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(8, 14, 24) };
        var lbl  = new Label { Text = skin.DisplayName, Size = new Size(118, 33), Location = new Point(0, 177), ForeColor = Color.FromArgb(200, 170, 110), Font = new Font("Segoe UI", 8f), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(200, 5, 10, 18) };
        card.Controls.AddRange(new Control[] { pic, lbl });
        return card;
    }

    void WireToggle(Panel card, SkinState state)
    {
        EventHandler toggle = (s, e) =>
        {
            state.Selected = !state.Selected;
            RefreshCard(state);
            UpdateCount();
        };
        card.Click += toggle;
        foreach (Control c in card.Controls) c.Click += toggle;
    }

    void RefreshCard(SkinState state)
    {
        if (!state.Card.IsHandleCreated && !InvokeRequired) return;
        void Update()
        {
            state.Card.BackColor = state.Selected ? Color.FromArgb(24, 40, 60) : Color.FromArgb(14, 24, 38);
            // Remove old overlay panel if exists
            var old = state.Card.Controls.OfType<Panel>().FirstOrDefault(p => p.Tag is string t && t == "overlay");
            if (old != null) state.Card.Controls.Remove(old);

            if (state.Selected)
            {
                var ov = new Panel { Size = new Size(118, 177), Location = new Point(0, 0), BackColor = Color.FromArgb(50, 200, 170, 110), Tag = "overlay" };
                ov.Paint += (s, e) =>
                {
                    e.Graphics.DrawString("✓", new Font("Segoe UI", 20f, FontStyle.Bold), new SolidBrush(Color.FromArgb(220, 200, 170, 110)), 88, 4);
                    e.Graphics.DrawRectangle(new Pen(Color.FromArgb(160, 130, 60), 2), 1, 1, 115, 174);
                };
                ov.Click += (s, e) => { state.Selected = !state.Selected; RefreshCard(state); UpdateCount(); };
                state.Card.Controls.Add(ov);
                ov.BringToFront();
            }
            else
            {
                state.Card.Invalidate();
            }
        }
        if (state.Card.InvokeRequired) state.Card.Invoke(Update);
        else Update();
    }

    async Task LoadThumbAsync(SkinState st)
    {
        var img = await _ddragon.GetThumbnailAsync(st.Skin.ChampKey, st.Skin.Num);
        if (img == null || IsDisposed || !IsHandleCreated) return;
        Invoke(() =>
        {
            var pic = st.Card.Controls.OfType<PictureBox>().FirstOrDefault();
            if (pic != null) { pic.SizeMode = PictureBoxSizeMode.Zoom; pic.Image = img; }
        });
    }

    void SetAll(bool v) { foreach (var st in _states) { st.Selected = v; RefreshCard(st); } UpdateCount(); }
    void UpdateCount() { int n = _states.Count(s => s.Selected); _lblCount.Text = $"{n} / {_states.Count} skins seleccionados"; }

    void Apply()
    {
        _col.IncludeAll = false;
        // Remove only THIS champion's existing entries — other champions' selections stay intact.
        // Previously this called SkinIds.Clear() which wiped the entire collection every time.
        _col.SkinIds.RemoveAll(id => id.StartsWith(_champ.Key + "_",
                                                    StringComparison.OrdinalIgnoreCase));
        foreach (var st in _states.Where(s => s.Selected))
            _col.AddSkin(st.Skin.ChampKey, st.Skin.Num);
        AnySelected = _states.Any(s => s.Selected);
        DialogResult = DialogResult.OK;
        Close();
    }

    Button HeaderBtn(string t, int x)
    {
        var b = new Button { Text = t, Size = new Size(60, 28), Location = new Point(x, 14), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(14, 24, 38), ForeColor = Color.FromArgb(200, 170, 110), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderColor = Color.FromArgb(50, 65, 85); return b;
    }

    Button FooterBtn(string t, int x, bool primary)
    {
        var b = new Button { Text = t, Size = new Size(primary ? 170 : 100, 38), Location = new Point(x, 9), FlatStyle = FlatStyle.Flat, BackColor = primary ? Color.FromArgb(20, 38, 58) : Color.FromArgb(12, 20, 32), ForeColor = Color.FromArgb(200, 170, 110), Font = new Font("Segoe UI", primary ? 10f : 9f, primary ? FontStyle.Bold : FontStyle.Regular), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderColor = primary ? Color.FromArgb(160, 130, 60) : Color.FromArgb(40, 55, 70); return b;
    }
}
