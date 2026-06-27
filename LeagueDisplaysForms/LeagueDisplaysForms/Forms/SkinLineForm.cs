using LeagueDisplaysForms.Models;
using LeagueDisplaysForms.Services;

namespace LeagueDisplaysForms.Forms;

/// <summary>
/// Busca skins por temática (Blood Moon, Star Guardian, PROJECT, etc.)
/// y crea colecciones automáticas.
/// </summary>
public class SkinLineForm : Form
{
    public Collection? ResultCollection { get; private set; }

    readonly DataDragonService _ddragon;
    readonly AppSettings       _settings;

    FlowLayoutPanel _flowResults   = null!;
    Label           _lblCount      = null!;
    TextBox         _txtSearch     = null!;
    Label           _lblLoading    = null!;
    Button          _btnCreate     = null!;
    int             _totalLoaded   = 0;
    bool            _loadingAll    = false;

    // Popular skin lines for quick access
    static readonly string[] Popular =
    [
        "Blood Moon", "Star Guardian", "PROJECT:", "K/DA", "KDA",
        "Nightbringer", "Dawnbringer", "Spirit Blossom", "Arcana",
        "High Noon", "Odyssey", "Dark Star", "Cosmic",
        "Battle Boss", "Pulsefire", "Heartseeker", "Ocean Song",
        "Prestige", "Victorious", "Championship", "Worlds",
        "Coven", "Infernal", "Dragon Slayer", "Elderwood",
        "Bewitching", "Sugar Rush", "Snow Day", "Winter Wonder"
    ];

    public SkinLineForm(DataDragonService ddragon, AppSettings settings)
    {
        _ddragon  = ddragon;
        _settings = settings;

        Text          = "COLECCIONES POR TEMÁTICA";
        Size          = new Size(860, 640);
        MinimumSize   = new Size(700, 500);
        BackColor     = Color.FromArgb(5, 10, 18);
        ForeColor     = Color.FromArgb(200, 170, 110);
        StartPosition = FormStartPosition.CenterParent;

        BuildUI();
        Shown += async (s, e) => await LoadAllSkinsAsync();
    }

    void BuildUI()
    {
        // ── Header ────────────────────────────────────────────────────────
        var header = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Color.FromArgb(12, 20, 32), Padding = new Padding(14, 10, 14, 8) };

        header.Controls.Add(new Label
        {
            Text = "COLECCIONES POR TEMÁTICA", Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = Color.FromArgb(200, 170, 110), Dock = DockStyle.Top, Height = 28
        });

        _lblLoading = new Label
        {
            Text = "Cargando skins...", Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(90, 74, 48), Dock = DockStyle.Top, Height = 18
        };
        header.Controls.Add(_lblLoading);

        // Search box
        var searchRow = new Panel { Dock = DockStyle.Top, Height = 34 };
        _txtSearch = new TextBox
        {
            PlaceholderText = "Buscar temática: Blood Moon, Star Guardian, PROJECT...",
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(12, 24, 38), ForeColor = Color.FromArgb(200, 170, 110),
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 11f)
        };
        _txtSearch.TextChanged += (s, e) => SearchSkinLine(_txtSearch.Text.Trim());
        searchRow.Controls.Add(_txtSearch);
        header.Controls.Add(searchRow);

        // Popular quick buttons
        var popularFlow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, BackColor = Color.FromArgb(12, 20, 32), AutoSize = false };
        foreach (var line in Popular)
        {
            var btn = new Button
            {
                Text = line, AutoSize = true, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(8, 14, 22), ForeColor = Color.FromArgb(138, 114, 72),
                Font = new Font("Segoe UI", 8f), Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 4, 0), Height = 24, Padding = new Padding(4, 0, 4, 0)
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(30, 45, 61);
            btn.Click += (s, e) => { _txtSearch.Text = line; SearchSkinLine(line); };
            popularFlow.Controls.Add(btn);
        }
        header.Controls.Add(popularFlow);

        // ── Results ───────────────────────────────────────────────────────
        _lblCount = new Label
        {
            Dock = DockStyle.Top, Height = 22,
            ForeColor = Color.FromArgb(90, 74, 48), Font = new Font("Segoe UI", 9f),
            Text = "", Padding = new Padding(8, 4, 0, 0)
        };

        _flowResults = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true,
            BackColor = Color.FromArgb(5, 10, 18), Padding = new Padding(8)
        };

        // ── Footer ────────────────────────────────────────────────────────
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(12, 20, 32) };

        _btnCreate = new Button
        {
            Text = "✓  Crear colección con estos skins",
            Size = new Size(260, 36), Location = new Point(290, 8),
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(20, 35, 54),
            ForeColor = Color.FromArgb(200, 170, 110), Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand, Enabled = false
        };
        _btnCreate.FlatAppearance.BorderColor = Color.FromArgb(200, 170, 110);
        _btnCreate.Click += CreateCollection;

        var btnClose = new Button
        {
            Text = "Cerrar", Size = new Size(80, 36), Location = new Point(560, 8),
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(12, 20, 32),
            ForeColor = Color.FromArgb(90, 74, 48), Cursor = Cursors.Hand
        };
        btnClose.FlatAppearance.BorderColor = Color.FromArgb(30, 45, 61);
        btnClose.Click += (s, e) => Close();
        footer.Controls.AddRange(new Control[] { _btnCreate, btnClose });

        Controls.AddRange(new Control[] { _flowResults, _lblCount, header, footer });
    }

    // ── Load all skins in background ──────────────────────────────────────
    async Task LoadAllSkinsAsync()
    {
        if (_loadingAll) return;
        _loadingAll = true;

        var toLoad = _ddragon.Champions.Where(c => c.Skins.Count == 0).ToList();
        int total  = _ddragon.Champions.Count;
        _totalLoaded = _ddragon.Champions.Count(c => c.Skins.Count > 0);

        foreach (var batch in toLoad.Chunk(8))
        {
            await Task.WhenAll(batch.Select(async c =>
            {
                var skins = await _ddragon.FetchSkinsAsync(c.Key);
                c.Skins.Clear();
                c.Skins.AddRange(skins);
                _totalLoaded++;
            }));

            Invoke(() =>
            {
                _lblLoading.Text = $"Cargando skins... {_totalLoaded}/{total} campeones";
                if (!string.IsNullOrWhiteSpace(_txtSearch.Text))
                    SearchSkinLine(_txtSearch.Text.Trim());
            });
        }

        Invoke(() =>
        {
            _lblLoading.Text = $"✓ {total} campeones cargados";
            if (!string.IsNullOrWhiteSpace(_txtSearch.Text))
                SearchSkinLine(_txtSearch.Text.Trim());
        });

        _loadingAll = false;
    }

    // ── Search & display results ──────────────────────────────────────────
    List<(Champion champ, Skin skin)> _currentResults = new();

    void SearchSkinLine(string query)
    {
        _flowResults.SuspendLayout();
        _flowResults.Controls.Clear();
        _currentResults.Clear();

        if (query.Length < 2) { _lblCount.Text = ""; _btnCreate.Enabled = false; _flowResults.ResumeLayout(); return; }

        var q = query.ToLower();

        foreach (var champ in _ddragon.Champions)
        {
            foreach (var skin in champ.Skins)
            {
                if (skin.Num == 0) continue; // skip defaults
                if (skin.Name.ToLower().Contains(q))
                {
                    _currentResults.Add((champ, skin));
                    _flowResults.Controls.Add(BuildResultCard(champ, skin));
                }
            }
        }

        _flowResults.ResumeLayout();

        int champCount = _currentResults.Select(r => r.champ.Key).Distinct().Count();
        _lblCount.Text = _currentResults.Count > 0
            ? $"  {_currentResults.Count} skins encontrados en {champCount} campeones"
            : $"  No se encontraron skins para \"{query}\"";

        _btnCreate.Enabled = _currentResults.Count > 0;
        _btnCreate.Text = $"✓  Crear colección \"{query}\" ({_currentResults.Count} skins)";
    }

    Panel BuildResultCard(Champion champ, Skin skin)
    {
        var card = new Panel
        {
            Size = new Size(100, 180), Margin = new Padding(4),
            BackColor = Color.FromArgb(16, 28, 44), Cursor = Cursors.Default
        };

        var pic = new PictureBox
        {
            Size = new Size(100, 155), Location = new Point(0, 0),
            SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(10, 18, 28)
        };
        var lbl = new Label
        {
            Text = $"{champ.Name}", Size = new Size(100, 25), Location = new Point(0, 155),
            ForeColor = Color.FromArgb(200, 170, 110), Font = new Font("Segoe UI", 7.5f),
            TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(210, 5, 10, 18)
        };
        card.Controls.AddRange(new Control[] { pic, lbl });
        card.Paint += (s, e) => e.Graphics.DrawRectangle(new Pen(Color.FromArgb(30, 45, 61)), 0, 0, 99, 179);

        // Load thumbnail async
        _ = Task.Run(async () =>
        {
            var img = await _ddragon.GetThumbnailAsync(skin.ChampKey, skin.Num);
            if (img != null && IsHandleCreated && !IsDisposed)
                Invoke(() => { pic.SizeMode = PictureBoxSizeMode.Zoom; pic.Image = img; });
        });

        return card;
    }

    // ── Create collection ─────────────────────────────────────────────────
    void CreateCollection(object? s, EventArgs e)
    {
        if (_currentResults.Count == 0) return;

        string name = _txtSearch.Text.Trim();

        // Check if collection with same name already exists
        var existing = _settings.Collections.FirstOrDefault(c =>
            c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (existing != null)
        {
            var r = MessageBox.Show(
                $"Ya existe una colección \"{name}\".\n¿Deseas reemplazarla?",
                "Colección existente", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r == DialogResult.No) return;
            _settings.Collections.Remove(existing);
        }

        var col = new Collection { Name = name, IncludeAll = false };
        foreach (var (champ, skin) in _currentResults)
            col.AddSkin(champ.Key, skin.Num);

        _settings.Collections.Add(col);
        _settings.ActiveCollectionId = col.Id;

        ResultCollection = col;
        DialogResult = DialogResult.OK;
        Close();
    }
}
