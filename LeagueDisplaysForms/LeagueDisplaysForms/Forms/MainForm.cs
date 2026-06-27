using LeagueDisplaysForms.Controls;
using LeagueDisplaysForms.Models;
using LeagueDisplaysForms.Screensaver;
using LeagueDisplaysForms.Services;

namespace LeagueDisplaysForms.Forms;

public partial class MainForm : Form
{
    readonly AppSettings       _settings;
    readonly DataDragonService _ddragon;
    readonly List<ChampionCard> _cards = new();
    WallpaperService?          _wallpaperSvc;
    bool _forceClose     = false;
    bool _startMinimized = false;
    int  _activeTab      = 1;   // 0=NOVEDADES, 1=CAMPEONES, 2=COLECCIONES, 3=SELECCIONADOS, 4=FONDOS

    // Lazy-build flags
    bool _novBuilt    = false;
    bool _colBuilt    = false;
    bool _fondosBuilt = false;

    // Only sync *_0 entries when user explicitly interacts with the CAMPEONES grid.
    // Prevents NOVEDADES/COLECCIONES specific skin picks from being overwritten.
    bool _campeonesModified = false;

    public MainForm(AppSettings settings, DataDragonService ddragon, bool startMinimized = false)
    {
        _settings      = settings;
        _ddragon       = ddragon;
        _startMinimized = startMinimized;

        InitializeComponent();

        // Use the application's own icon for the system tray
        try { trayIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application; }
        catch { trayIcon.Icon = SystemIcons.Application; }

        lblPatch.Text = $"Parche {ddragon.Version}";

        // Placeholder text via events (compatible with all .NET 8 WinForms builds)
        txtSearch.Text = "🔍  Buscar...";
        txtSearch.ForeColor = Color.FromArgb(60, 50, 32);
        txtSearch.GotFocus  += (s, e) => { if (txtSearch.Text.StartsWith("🔍")) { txtSearch.Text = ""; txtSearch.ForeColor = Color.FromArgb(200, 170, 110); } };
        txtSearch.LostFocus += (s, e) => { if (txtSearch.Text.Trim().Length == 0) { txtSearch.Text = "🔍  Buscar..."; txtSearch.ForeColor = Color.FromArgb(60, 50, 32); } };
        txtSearch.TextChanged        += (s, e) => ApplyFilter();
        cmbFilter.SelectedIndexChanged += (s, e) => ApplyFilter();

        // Nav buttons
        btnNavNovedades.Click      += (s, e) => SwitchTab(0);
        btnNavCampeones.Click      += (s, e) => SwitchTab(1);
        btnNavColecciones.Click    += (s, e) => SwitchTab(2);
        btnNavSeleccionados.Click  += (s, e) => SwitchTab(3);
        btnNavFondos.Click         += (s, e) => SwitchTab(4);
        btnToggleSettings.Click += (s, e) => ToggleSettings();

        btnSave.Click      += (s, e) => SaveConfig();
        btnTest.Click      += (s, e) => TestScreensaver();
        btnWallpaper.Click += (s, e) =>
        {
            if (_wallpaperSvc != null) _wallpaperSvc.Advance();
            else lblSaveStatus.Text = "⚠  Espera a que la app termine de cargar";
        };

        FormClosing += OnFormClosing;
        Shown       += OnShown;

        // Version watcher
        ddragon.VersionUpdated += v =>
        {
            if (IsHandleCreated)
                Invoke(() => lblPatch.Text = $"Parche {v}  🆕");
        };
        ddragon.StartVersionWatcher();

        BuildSettingsPanel();
        UpdateNavStyle();
    }

    // ── Startup ────────────────────────────────────────────────────────────
    async void OnShown(object? s, EventArgs e)
    {
        // Started via Windows auto-start (/tray) → go straight to the system tray
        // without showing the window.  The user can open it from the tray icon.
        if (_startMinimized)
        {
            Hide();
            trayIcon.Visible = true;
            // No balloon tip here — it fires every login and would be annoying
        }

        // Preload cached thumbnails from disk into RAM (fast, background)
        _ = DataDragonService.PreloadCacheAsync();

        // Start wallpaper rotation service
        _wallpaperSvc = new WallpaperService(_settings, _ddragon.Champions);
        _wallpaperSvc.StatusChanged += msg =>
        { if (IsHandleCreated) Invoke(() => lblSaveStatus.Text = msg); };
        if (_settings.WallpaperEnabled) _ = _wallpaperSvc.ApplySlideshowAsync();

        var col = _settings.GetActiveCollection();

        flowChamps.SuspendLayout();
        foreach (var champ in _ddragon.Champions)
        {
            var card = new ChampionCard(champ)
            {
                Selected = col.IncludeAll || col.ContainsSkin(champ.Key, 0),
                Margin   = new Padding(5),
            };
            card.SelectionChanged    += _ => { _campeonesModified = true; SyncCollectionFromUI(); UpdateStatus(); };
            card.SkinPickerRequested += c => OpenSkinPicker(c);
            _cards.Add(card);
            flowChamps.Controls.Add(card);
        }
        flowChamps.ResumeLayout();
        UpdateStatus();

        // Size champion cards so exactly 3 fit per row; keep 3 columns on resize
        void ResizeChampCards()
        {
            int w = CalcColWidth(flowChamps, 3, 5);
            int h = (int)(w * 1.30);    // portrait aspect: show upper ~55% of loading art
            flowChamps.SuspendLayout();
            foreach (var c in _cards) c.Size = new Size(w, h);
            flowChamps.ResumeLayout();
        }
        ResizeChampCards();
        flowChamps.SizeChanged += (_, _) => ResizeChampCards();

        // Load thumbnails for champion cards in background (batches of 8)
        await Task.WhenAll(_cards.Chunk(8).Select(batch =>
            Task.WhenAll(batch.Select(c => c.LoadThumbnailAsync(_ddragon)))));

        // Pre-download ALL default splash arts in background so wallpaper switching is instant.
        // Also pre-downloads any specific skins selected in the collection.
        _ = Task.Run(async () =>
        {
            // Always preload default splash for every champion
            var targets = _ddragon.Champions.Select(c => (c.Key, 0)).ToList();

            // Also include specifically selected non-default skins
            var col = _settings.GetActiveCollection();
            if (!col.IncludeAll)
            {
                foreach (var id in col.SkinIds)
                {
                    var p = id.Split('_');
                    if (p.Length > 1 && int.TryParse(p[1], out int n) && n > 0)
                        targets.Add((p[0], n));
                }
            }

            int lastReported = -1;
            await _ddragon.PreloadSplashArtsAsync(targets, (done, total) =>
            {
                int pct = done * 100 / total;
                // Update status bar roughly every 5%
                if (pct >= lastReported + 5 && IsHandleCreated)
                {
                    lastReported = pct;
                    Invoke(() => lblSaveStatus.Text = $"⬇ Precargando fondos... {done}/{total}");
                }
            });
            if (IsHandleCreated) Invoke(() => lblSaveStatus.Text = $"✓ {_ddragon.Champions.Count} fondos en caché");
        });
    }

    // ── Tab switching ──────────────────────────────────────────────────────
    void SwitchTab(int tab)
    {
        _activeTab = tab;

        pnlNovedades.Visible      = tab == 0;
        pnlCampeones.Visible      = tab == 1;
        pnlColecciones.Visible    = tab == 2;
        pnlSeleccionados.Visible  = tab == 3;
        pnlFondos.Visible         = tab == 4;
        pnlSearch.Visible         = tab == 1;   // search only in CAMPEONES

        UpdateNavStyle();

        if (tab == 0 && !_novBuilt)    _ = BuildNovedadesAsync();
        if (tab == 2 && !_colBuilt)    _ = BuildColeccionesAsync();
        if (tab == 3)                  _ = BuildSeleccionadosAsync();   // always rebuild
        if (tab == 4 && !_fondosBuilt) _ = BuildFondosAsync();
    }

    void UpdateNavStyle()
    {
        static void Style(Button b, bool active)
        {
            b.BackColor = active ? Color.FromArgb(20, 32, 50) : Color.FromArgb(8, 14, 24);
            b.ForeColor = active ? Color.FromArgb(200, 170, 110) : Color.FromArgb(90, 74, 48);
            b.FlatAppearance.BorderColor = active ? Color.FromArgb(80, 66, 42) : Color.FromArgb(8, 14, 24);
        }
        Style(btnNavNovedades,     _activeTab == 0);
        Style(btnNavCampeones,     _activeTab == 1);
        Style(btnNavColecciones,   _activeTab == 2);
        Style(btnNavSeleccionados, _activeTab == 3);
        Style(btnNavFondos,        _activeTab == 4);
    }

    // ── NOVEDADES tab (built lazily on first access) ───────────────────────
    async Task BuildNovedadesAsync()
    {
        _novBuilt = true;
        pnlNovedades.Controls.Clear();

        var loading = LoadingLabel("Buscando últimas novedades...");
        pnlNovedades.Controls.Add(loading);

        try
        {
            var newest = await _ddragon.GetNewestSkinsAsync(9);

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoScroll = true,
                BackColor = Color.FromArgb(5, 10, 18),
                WrapContents = true, FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(8),
            };

            foreach (var skin in newest)
            {
                var col  = _settings.GetActiveCollection();
                bool sel = col.IncludeAll || col.ContainsSkin(skin.ChampKey, skin.Num);
                var card = new SkinCard(skin, sel) { Margin = new Padding(5) };
                card.SelectionToggled += c =>
                {
                    if (c.Selected) _settings.GetActiveCollection().AddSkin(c.Skin.ChampKey, c.Skin.Num);
                    else            _settings.GetActiveCollection().RemoveSkin(c.Skin.ChampKey, c.Skin.Num);
                    _settings.GetActiveCollection().IncludeAll = false;
                    UpdateStatus();
                };
                flow.Controls.Add(card);
            }

            // Size nov cards to exactly 3 columns; keep 3 on resize
            void ResizeNovCards()
            {
                int w = CalcColWidth(flow, 3, 5);
                int h = (int)(w * 1.30);
                flow.SuspendLayout();
                foreach (var c in flow.Controls.OfType<SkinCard>()) c.Size = new Size(w, h);
                flow.ResumeLayout();
            }
            flow.SizeChanged += (_, _) => ResizeNovCards();

            if (IsHandleCreated) Invoke(() =>
            {
                pnlNovedades.Controls.Clear();
                pnlNovedades.Controls.Add(flow);
                ResizeNovCards();
            });

            // Load thumbnails in background
            await Task.WhenAll(flow.Controls.OfType<SkinCard>()
                .Chunk(9).Select(b => Task.WhenAll(b.Select(c => c.LoadThumbnailAsync(_ddragon)))));
        }
        catch (Exception ex)
        {
            if (IsHandleCreated) Invoke(() =>
            {
                pnlNovedades.Controls.Clear();
                pnlNovedades.Controls.Add(LoadingLabel($"Error: {ex.Message}"));
            });
        }
    }

    // ── COLECCIONES tab (built lazily on first access) ─────────────────────
    async Task BuildColeccionesAsync()
    {
        _colBuilt = true;
        pnlColecciones.Controls.Clear();

        var loading = LoadingLabel("Cargando skin lines...");
        pnlColecciones.Controls.Add(loading);

        int done = 0, total = 0;

        try
        {
            // FetchSkinLinesAsync now uses CDragon (3–4 network steps) rather than
            // per-champion DDragon downloads, so progress fires 4 times, not 170.
            var stepLabels = new[] { "Obteniendo IDs de campeones...", "Cargando nombres...",
                                     "Cargando datos de colecciones...", "Procesando...", "✓" };
            var skinLines = await _ddragon.FetchSkinLinesAsync((d, t) =>
            {
                if (IsHandleCreated) Invoke(() =>
                {
                    loading.Text       = d < stepLabels.Length ? stepLabels[d] : "Procesando...";
                    lblSaveStatus.Text = "⬇  Cargando colecciones...";
                });
            });

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoScroll = true,
                BackColor = Color.FromArgb(5, 10, 18),
                WrapContents = true, FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10),
            };

            if (skinLines.Count == 0)
            {
                flow.Controls.Add(new Label
                {
                    Text = "No se encontraron colecciones.\n\nIntenta de nuevo en unos segundos.",
                    Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.FromArgb(130, 108, 68), Font = new Font("Segoe UI", 11f),
                });
            }
            else
            {
                foreach (var line in skinLines)
                {
                    var card = new SkinLineCard(line) { Margin = new Padding(6) };
                    card.Clicked += c => OpenSkinLineDetail(c.SkinLine);
                    flow.Controls.Add(card);
                }
            }

            // Size skin-line cards to exactly 3 columns; keep 3 on resize
            void ResizeColCards()
            {
                int w = CalcColWidth(flow, 3, 6);
                int h = (int)(w * 1.28);    // portrait aspect — loading art top portion
                flow.SuspendLayout();
                foreach (var c in flow.Controls.OfType<SkinLineCard>()) c.Size = new Size(w, h);
                flow.ResumeLayout();
            }
            flow.SizeChanged += (_, _) => ResizeColCards();

            if (IsHandleCreated) Invoke(() =>
            {
                pnlColecciones.Controls.Clear();
                pnlColecciones.Controls.Add(flow);
                ResizeColCards();   // size after panel is attached and has real width
                lblSaveStatus.Text = skinLines.Count > 0
                    ? $"✓ {skinLines.Count} colecciones cargadas"
                    : "⚠  Sin colecciones — vuelve a abrir la pestaña para reintentar";
                // On empty result, allow retry (user switches away + back)
                if (skinLines.Count == 0) _colBuilt = false;
            });

            // Load 1 cover thumbnail per card in background, 12 concurrent at a time
            await Task.WhenAll(flow.Controls.OfType<SkinLineCard>()
                .Chunk(12).Select(b => Task.WhenAll(b.Select(c => c.LoadThumbnailsAsync(_ddragon)))));
        }
        catch (Exception ex)
        {
            if (IsHandleCreated) Invoke(() =>
            {
                pnlColecciones.Controls.Clear();
                pnlColecciones.Controls.Add(LoadingLabel($"❌  Error al cargar colecciones:\n{ex.Message}"));
                lblSaveStatus.Text = $"❌ Error: {ex.Message}";
            });
        }

        // Allow re-entering if user switches tabs and comes back
        _colBuilt = false;
    }

    // ── FONDOS ANIMADOS tab (built lazily on first access) ────────────────────
    async Task BuildFondosAsync()
    {
        _fondosBuilt = true;
        pnlFondos.Controls.Clear();

        var loading = LoadingLabel("Cargando fondos animados...");
        pnlFondos.Controls.Add(loading);

        try
        {
            if (IsHandleCreated) Invoke(() => loading.Text = "Descargando mapa de animaciones...");
            var animMap = await DataDragonService.FetchAnimatedSplashMapAsync();

            if (animMap.Count == 0)
            {
                if (IsHandleCreated) Invoke(() =>
                {
                    pnlFondos.Controls.Clear();
                    pnlFondos.Controls.Add(LoadingLabel(
                        "No se encontraron fondos animados.\n\nIntenta de nuevo más tarde."));
                });
                _fondosBuilt = false;
                return;
            }

            // Champion name lookup
            var champNames = DataDragonService.GetFallbackChampions()
                .ToDictionary(c => c.Key, c => c.Name);

            // Skin name lookup from local cache (best-effort)
            var skinNames = new Dictionary<string, string>();
            try
            {
                var cachePath = ConfigService.SkinDataPath(_ddragon.Version);
                if (File.Exists(cachePath))
                {
                    var json = await File.ReadAllTextAsync(cachePath);
                    var all  = System.Text.Json.JsonSerializer.Deserialize<List<Skin>>(json);
                    if (all != null)
                        foreach (var sk in all)
                            skinNames[$"{sk.ChampKey}_{sk.Num}"] = sk.Name;
                }
            }
            catch { }

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoScroll = true,
                BackColor = Color.FromArgb(5, 10, 18),
                WrapContents = true, FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10),
            };

            foreach (var (key, url) in animMap.OrderBy(kv => kv.Key))
            {
                var parts     = key.Split('_');
                string champKey = parts[0];
                int num         = parts.Length > 1 && int.TryParse(parts[1], out var n) ? n : 0;
                string champName = champNames.TryGetValue(champKey, out var cn) ? cn : champKey;
                string skinName  = skinNames.TryGetValue(key, out var sn) ? sn
                    : (num == 0 ? champName : $"{champName} Skin #{num}");

                bool selF = _settings.AnimatedSkinIds.Contains($"{champKey}_{num}");

                var card = new Controls.FondosCard(champKey, num, url, champName, skinName, selF)
                    { Margin = new Padding(6) };
                card.PreviewRequested += c => ShowAnimatedPreview(c.VideoUrl, c.SkinTitle);
                card.SelectionToggled += c =>
                {
                    var id = $"{c.ChampKey}_{c.SkinNum}";
                    if (c.Selected) { if (!_settings.AnimatedSkinIds.Contains(id)) _settings.AnimatedSkinIds.Add(id); }
                    else            _settings.AnimatedSkinIds.Remove(id);
                    UpdateStatus();
                };
                flow.Controls.Add(card);
            }

            // Size to exactly 3 columns; keep 3 on resize
            void ResizeFondosCards()
            {
                int w = CalcColWidth(flow, 3, 6);
                int h = (int)(w * 1.28);
                flow.SuspendLayout();
                foreach (var c in flow.Controls.OfType<Controls.FondosCard>()) c.Size = new Size(w, h);
                flow.ResumeLayout();
            }
            flow.SizeChanged += (_, _) => ResizeFondosCards();

            if (IsHandleCreated) Invoke(() =>
            {
                pnlFondos.Controls.Clear();
                pnlFondos.Controls.Add(flow);
                ResizeFondosCards();
                lblSaveStatus.Text = $"✓ {animMap.Count} fondos animados";
            });

            // Load thumbnails in background
            await Task.WhenAll(flow.Controls.OfType<Controls.FondosCard>()
                .Chunk(12).Select(b => Task.WhenAll(b.Select(c => c.LoadThumbnailAsync(_ddragon)))));
        }
        catch (Exception ex)
        {
            if (IsHandleCreated) Invoke(() =>
            {
                pnlFondos.Controls.Clear();
                pnlFondos.Controls.Add(LoadingLabel($"❌  Error al cargar fondos animados:\n{ex.Message}"));
            });
            _fondosBuilt = false;
        }
    }

    void ShowAnimatedPreview(string videoUrl, string title)
    {
        var preview = new AnimatedPreviewForm(videoUrl, title);
        preview.ShowDialog(this);
    }

    // ── SELECCIONADOS tab (rebuilt on every visit) ─────────────────────────
    async Task BuildSeleccionadosAsync()
    {
        pnlSeleccionados.Controls.Clear();

        var col = _settings.GetActiveCollection();

        // Header strip
        var header = new Panel
        {
            Dock = DockStyle.Top, Height = 46,
            BackColor = Color.FromArgb(10, 18, 30), Padding = new Padding(14, 0, 14, 0),
        };
        var lblCount = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(200, 170, 110), Font = new Font("Segoe UI", 10f, FontStyle.Bold),
        };
        var btnClear = new Button
        {
            Text = "Limpiar selección", Dock = DockStyle.Right, Width = 140, Height = 34,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(14, 24, 38),
            ForeColor = Color.FromArgb(180, 60, 60), Font = new Font("Segoe UI", 8.5f),
            Cursor = Cursors.Hand,
        };
        btnClear.FlatAppearance.BorderColor = Color.FromArgb(80, 30, 30);
        header.Controls.Add(lblCount);
        header.Controls.Add(btnClear);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true,
            BackColor = Color.FromArgb(5, 10, 18),
            WrapContents = true, FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(8),
        };

        // Try to load the skin name cache so we can show real skin names
        var skinNameLookup = new Dictionary<string, string>();
        try
        {
            var cachePath = ConfigService.SkinDataPath(_ddragon.Version);
            if (File.Exists(cachePath))
            {
                var cached = await File.ReadAllTextAsync(cachePath);
                var allSkins = System.Text.Json.JsonSerializer.Deserialize<List<Skin>>(cached);
                if (allSkins != null)
                    foreach (var sk in allSkins)
                        skinNameLookup[$"{sk.ChampKey}_{sk.Num}"] = sk.Name;
            }
        }
        catch { }

        // Build skin list from collection
        var skins = col.IncludeAll
            ? _ddragon.Champions.Select(c => new Skin { ChampKey = c.Key, Num = 0, Name = c.Name }).ToList()
            : col.SkinIds.Select(id =>
            {
                var p = id.Split('_');
                int num = p.Length > 1 && int.TryParse(p[1], out int n) ? n : 0;
                var champName = _ddragon.Champions.FirstOrDefault(c => c.Key == p[0])?.Name ?? p[0];
                // For num=0 show the champion name; for specific skins look up the real name
                var skinName = num == 0
                    ? champName
                    : skinNameLookup.TryGetValue(id, out var sn) ? sn : $"Skin #{num}";
                return new Skin { ChampKey = p[0], Num = num, Name = skinName };
            }).ToList();

        lblCount.Text = col.IncludeAll
            ? $"  Todos los campeones ({_ddragon.Champions.Count})"
            : $"  {skins.Count} skin{(skins.Count != 1 ? "s" : "")} seleccionad{(skins.Count != 1 ? "os" : "o")}";

        if (skins.Count == 0)
        {
            flow.Controls.Add(new Label
            {
                Text = "No hay nada seleccionado.\nVe a CAMPEONES o COLECCIONES para agregar skins.",
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(60, 50, 32), Font = new Font("Segoe UI", 11f),
            });
        }
        else
        {
            foreach (var skin in skins)
            {
                var card = new Controls.SkinCard(skin, true) { Margin = new Padding(5) };
                card.SelectionToggled += c =>
                {
                    if (!c.Selected)
                    {
                        col.RemoveSkin(c.Skin.ChampKey, c.Skin.Num);
                        // Also deselect in champion grid if it was a _0 entry
                        if (c.Skin.Num == 0)
                        {
                            var gridCard = _cards.FirstOrDefault(x => x.Champion.Key == c.Skin.ChampKey);
                            if (gridCard != null) gridCard.Selected = false;
                        }
                        flow.Controls.Remove(card);
                        lblCount.Text = $"  {flow.Controls.Count} skin{(flow.Controls.Count != 1 ? "s" : "")} seleccionad{(flow.Controls.Count != 1 ? "os" : "o")}";
                    }
                };
                flow.Controls.Add(card);
            }
        }

        btnClear.Click += (s, e) =>
        {
            col.IncludeAll = false;
            col.SkinIds.Clear();
            foreach (var c in _cards) c.Selected = false;
            _ = BuildSeleccionadosAsync();
            UpdateStatus();
        };

        // Wire up: add header first (Top), then flow (Fill)
        pnlSeleccionados.Controls.Add(flow);
        pnlSeleccionados.Controls.Add(header);

        // Load thumbnails in background
        await Task.WhenAll(flow.Controls.OfType<Controls.SkinCard>()
            .Chunk(8).Select(b => Task.WhenAll(b.Select(c => c.LoadThumbnailAsync(_ddragon)))));
    }

    Label LoadingLabel(string text) => new Label
    {
        Text = text, Dock = DockStyle.Fill,
        ForeColor = Color.FromArgb(130, 108, 68), Font = new Font("Segoe UI", 12f),
        TextAlign = ContentAlignment.MiddleCenter,
    };

    // ── Settings panel ─────────────────────────────────────────────────────
    void BuildSettingsPanel()
    {
        // ── SCREENSAVER ───────────────────────────────────────────────────
        var lbSaver = SLabel("SCREENSAVER");
        var lbDur   = RLabel($"Tiempo por imagen: {_settings.SlideSeconds} s");
        var trkDur  = new TrackBar
        {
            Minimum = 5, Maximum = 60, Value = _settings.SlideSeconds,
            TickFrequency = 5, Dock = DockStyle.Top, Height = 36,
        };
        trkDur.ValueChanged += (s, e) =>
        {
            _settings.SlideSeconds = trkDur.Value;
            lbDur.Text = $"Tiempo por imagen: {trkDur.Value} s";
        };

        var chkName = SettingsCheck("Mostrar nombre del campeón", _settings.ShowChampName);
        chkName.CheckedChanged += (s, e) => _settings.ShowChampName = chkName.Checked;

        var btnReg = SBtn("Registrar screensaver en el sistema");
        btnReg.Click += (s, e) => RegisterScreensaver();

        // ── FONDO DE ESCRITORIO ───────────────────────────────────────────
        var lbWall = SLabel("FONDO DE ESCRITORIO");

        var chkWp = SettingsCheck("🖼  Aplicar carrusel automáticamente al guardar", _settings.WallpaperEnabled);
        chkWp.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        chkWp.ForeColor = Color.FromArgb(200, 170, 110);
        chkWp.CheckedChanged += (s, e) =>
        {
            _settings.WallpaperEnabled = chkWp.Checked;
            SaveConfig(silent: true);
        };

        var lbInterval = RLabel("Cambiar imagen cada:");
        int[] mins = { 1, 5, 15, 30, 60, 120, 240 };
        var cmbInt = SettingsCombo(new[] { "1 min", "5 min", "15 min", "30 min", "1 hora", "2 horas", "4 horas" });
        cmbInt.SelectedIndex = Array.IndexOf(mins, _settings.WallpaperMinutes) is int mi && mi >= 0 ? mi : 3;
        cmbInt.SelectedIndexChanged += (s, e) =>
        {
            _settings.WallpaperMinutes = mins[cmbInt.SelectedIndex];
            _wallpaperSvc?.UpdateOptions();
        };

        var chkRandom = SettingsCheck("Orden aleatorio", _settings.WallpaperRandom);
        chkRandom.CheckedChanged += (s, e) =>
        {
            _settings.WallpaperRandom = chkRandom.Checked;
            _wallpaperSvc?.UpdateOptions();
        };

        var lbFit = RLabel("Ajuste de imagen:");
        var cmbFit = SettingsCombo(new[] { "Fill", "Fit", "Stretch", "Center", "Tile", "Span" });
        cmbFit.SelectedIndex = Math.Max(0, Array.IndexOf(new[] { "Fill","Fit","Stretch","Center","Tile","Span" }, _settings.WallpaperFit));
        cmbFit.SelectedIndexChanged += (s, e) =>
        {
            _settings.WallpaperFit = cmbFit.SelectedItem?.ToString() ?? "Fill";
            _wallpaperSvc?.UpdateOptions();
        };

        // Primary: sync images + activate Windows native slideshow
        var btnApplySlideshow = SBtn("🔄  Aplicar carrusel ahora");
        btnApplySlideshow.ForeColor = Color.FromArgb(200, 170, 110);
        btnApplySlideshow.Click += (s, e) =>
        {
            SaveConfig(silent: true);
            if (_wallpaperSvc != null) _ = _wallpaperSvc.ApplySlideshowAsync();
        };

        // Secondary: advance Windows slideshow to next image instantly
        var btnNext = SBtn("⏭  Siguiente imagen");
        btnNext.Click += (s, e) => _wallpaperSvc?.Advance();

        var lbNote = RLabel("El carrusel persiste aunque la app esté cerrada.");
        lbNote.Font = new Font("Segoe UI", 7.5f, FontStyle.Italic);

        // ── SISTEMA ───────────────────────────────────────────────────────
        var lbSys = SLabel("SISTEMA");

        var chkTray = SettingsCheck("📦  Minimizar a la bandeja al cerrar", _settings.MinimizeToTray);
        chkTray.CheckedChanged += (s, e) => _settings.MinimizeToTray = chkTray.Checked;

        var chkStartup = SettingsCheck("🚀  Iniciar con Windows", ConfigService.IsAutoStartEnabled());
        chkStartup.CheckedChanged += (s, e) =>
        {
            ConfigService.SetAutoStart(chkStartup.Checked);
            lblSaveStatus.Text = chkStartup.Checked
                ? "✓ Se iniciará automáticamente con Windows"
                : "✓ Auto-inicio desactivado";
        };

        // Note: DockStyle.Top stacks bottom-to-top in Controls order, so add in reverse visual order
        pnlSettings.Controls.AddRange(new Control[]
        {
            lbSaver, lbDur, trkDur, chkName, btnReg,
            lbWall, chkWp, lbInterval, cmbInt, chkRandom, lbFit, cmbFit,
            btnApplySlideshow, btnNext, lbNote,
            lbSys, chkTray, chkStartup
        });
    }

    static CheckBox SettingsCheck(string text, bool value) => new CheckBox
    {
        Text = text, Checked = value,
        ForeColor = Color.FromArgb(160, 135, 85),
        AutoSize = false, Height = 26, Dock = DockStyle.Top,
    };

    static ComboBox SettingsCombo(string[] items)
    {
        var c = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(12, 24, 38), ForeColor = Color.FromArgb(200, 170, 110),
            Dock = DockStyle.Top, Height = 26,
        };
        c.Items.AddRange(items);
        return c;
    }

    void ToggleSettings()
    {
        pnlSettings.Visible = !pnlSettings.Visible;
        btnToggleSettings.BackColor = pnlSettings.Visible
            ? Color.FromArgb(20, 32, 50)
            : Color.FromArgb(12, 20, 32);
        btnToggleSettings.ForeColor = pnlSettings.Visible
            ? Color.FromArgb(200, 170, 110)
            : Color.FromArgb(90, 74, 48);
    }

    // ── 3-column grid sizing ──────────────────────────────────────────────────
    /// <summary>
    /// Returns the card width that fills exactly <paramref name="cols"/> columns in
    /// <paramref name="flow"/>, accounting for the panel's padding and each card's margin.
    /// </summary>
    static int CalcColWidth(FlowLayoutPanel flow, int cols, int cardMarginEachSide)
    {
        int available = flow.ClientSize.Width;
        if (available <= 0) available = 1200;   // fallback before first layout
        int w = (available - flow.Padding.Horizontal - cols * cardMarginEachSide * 2) / cols;
        return Math.Max(200, w);
    }

    // ── Filter (CAMPEONES tab) ─────────────────────────────────────────────
    void ApplyFilter()
    {
        string q = txtSearch.Text.StartsWith("🔍") ? "" : txtSearch.Text.Trim().ToLower();
        int    f = cmbFilter.SelectedIndex;
        flowChamps.SuspendLayout();
        foreach (var card in _cards)
        {
            bool mq = q.Length == 0 || card.ChampionName.ToLower().Contains(q);
            bool mf = f switch { 1 => card.Selected, 2 => !card.Selected, _ => true };
            card.Visible = mq && mf;
        }
        flowChamps.ResumeLayout();
        UpdateStatus();
    }

    void UpdateStatus()
    {
        int sel = _cards.Count(c => c.Selected);
        lblStatus.Text = $"  {sel} de {_ddragon.Champions.Count} campeones · Parche {_ddragon.Version}";
    }

    // ── Actions ────────────────────────────────────────────────────────────

    // Rebuilds *_0 entries from the CAMPEONES grid.
    // Only runs if the user explicitly changed something in that grid (_campeonesModified).
    // This protects specific skin picks from NOVEDADES/COLECCIONES from being overwritten.
    void SyncCollectionFromUI()
    {
        if (!_campeonesModified) return;
        var col = _settings.GetActiveCollection();
        col.IncludeAll = false;
        // Only update champion-level (*_0) entries.
        // Specific skin picks (non-zero nums) from NOVEDADES/COLECCIONES are left intact.
        col.SkinIds.RemoveAll(id => id.EndsWith("_0"));
        foreach (var card in _cards.Where(c => c.Selected))
            col.AddSkin(card.Champion.Key, 0);
    }

    void SaveConfig(bool silent = false)
    {
        // SyncCollectionFromUI is NOT called here — it runs in real-time via SelectionChanged.
        // Calling it here would regenerate *_0 entries from cards that were initialised
        // with Selected=true (IncludeAll default), wiping specific skin picks.
        ConfigService.Save(_settings);
        int count = _settings.GetActiveCollection().SkinIds.Count;
        string label = _settings.GetActiveCollection().IncludeAll
            ? "✓ Guardado — todos los campeones"
            : $"✓ Guardado — {count} entrada{(count != 1 ? "s" : "")}";
        if (!silent)
        {
            lblSaveStatus.Text = label;
            // Auto-apply the Windows slideshow when the user explicitly clicks Guardar
            if (_settings.WallpaperEnabled && _wallpaperSvc != null)
                _ = _wallpaperSvc.ApplySlideshowAsync();
        }
    }

    void TestScreensaver()
    {
        SaveConfig(silent: true);
        using var scr = new ScreensaverForm(Rectangle.Empty);
        scr.ShowDialog(this);
    }

    void OpenSkinPicker(ChampionCard card)
    {
        using var f = new SkinPickerForm(card.Champion, _settings.GetActiveCollection(), _ddragon);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            // SkinPickerForm already wrote specific key_num entries directly into the collection.
            // Do NOT call SyncCollectionFromUI() here — it would overwrite those with key_0.
            card.Selected = f.AnySelected;
            UpdateStatus();
            // Auto-save so the selection persists immediately
            ConfigService.Save(_settings);
            int count = _settings.GetActiveCollection().SkinIds.Count;
            lblSaveStatus.Text = $"✓ {count} skin{(count != 1 ? "s" : "")} guardad{(count != 1 ? "os" : "o")}";
        }
    }

    void OpenSkinLineDetail(SkinLine skinLine)
    {
        using var f = new SkinLineDetailForm(skinLine, _settings.GetActiveCollection(), _ddragon);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            _settings.GetActiveCollection().IncludeAll = false;
            ConfigService.Save(_settings);
            lblSaveStatus.Text = $"✓ {skinLine.Name} agregado";
        }
    }


    void RegisterScreensaver()
    {
        try
        {
            var exe = System.Reflection.Assembly.GetExecutingAssembly().Location.Replace(".dll", ".exe");
            Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "SCRNSAVE.EXE", exe);
            Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "ScreenSaveActive", "1");
            lblSaveStatus.Text = "✓ Screensaver registrado";
        }
        catch (Exception ex) { lblSaveStatus.Text = $"Error: {ex.Message}"; }
    }

    void TrayNextWallpaper() => _wallpaperSvc?.Advance();

    void OnFormClosing(object? s, FormClosingEventArgs e)
    {
        if (!_forceClose && _settings.MinimizeToTray && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            trayIcon.Visible = true;
            trayIcon.ShowBalloonTip(2000, "League Displays", "Sigue corriendo en segundo plano.", ToolTipIcon.Info);
        }
        else
        {
            trayIcon.Visible = false;
            _wallpaperSvc?.Dispose();
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────
    Label SLabel(string text) => new Label
    {
        Text = text, ForeColor = Color.FromArgb(80, 66, 42),
        Font = new Font("Segoe UI", 8f, FontStyle.Bold),
        AutoSize = true, Margin = new Padding(0, 10, 0, 4),
    };

    Label RLabel(string text) => new Label
    {
        Text = text, ForeColor = Color.FromArgb(140, 116, 72),
        AutoSize = true, Margin = new Padding(0, 2, 0, 2),
    };

    Button SBtn(string text)
    {
        var b = new Button
        {
            Text = text, Dock = DockStyle.Top, Height = 32,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(10, 20, 32),
            ForeColor = Color.FromArgb(160, 130, 80), Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 8.5f), Margin = new Padding(0, 4, 0, 0),
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(40, 32, 18);
        return b;
    }
}
