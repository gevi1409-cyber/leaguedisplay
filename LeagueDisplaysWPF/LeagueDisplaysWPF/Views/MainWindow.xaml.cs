using LeagueDisplaysWPF.Models;
using LeagueDisplaysWPF.Services;
using LeagueDisplaysWPF.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LeagueDisplaysWPF.Views;

public partial class MainWindow : Window
{
    readonly AppSettings       _settings;
    readonly DataDragonService _ddragon;
    readonly WallpaperService  _wallpaper;
    readonly List<ChampionVM>  _allChamps = new();
    List<ChampionVM>           _filtered  = new();
    bool                       _loading   = false;

    public MainWindow(AppSettings settings, DataDragonService ddragon)
    {
        InitializeComponent();
        _settings  = settings;
        _ddragon   = ddragon;
        _wallpaper = new WallpaperService(settings, ddragon.Champions);
        _wallpaper.StatusChanged += s => Dispatcher.Invoke(() => SaveStatus.Text = s);

        PatchLabel.Text = $"Parche {ddragon.Version}";

        // Add converters to resources
        Resources["BoolToVis"] = new BooleanToVisibilityConverter();

        Loaded   += OnLoaded;
        Closing  += OnClosing;
        RightTabs.SelectionChanged += OnTabChanged;

        // Start wallpaper timer if enabled
        if (settings.WallpaperEnabled)
            _wallpaper.StartTimer();
    }

    // ── Startup ───────────────────────────────────────────────────────────
    async void OnLoaded(object s, RoutedEventArgs e)
    {
        _loading = true;
        var col = _settings.GetActiveCollection();

        // Build champion VMs
        foreach (var champ in _ddragon.Champions)
        {
            var vm = new ChampionVM(champ, col);
            _allChamps.Add(vm);
        }

        ApplyFilter();
        BuildRightPanel();
        UpdateStatusBar();

        // Load thumbnails in background
        await LoadThumbnailsAsync();
        _loading = false;
    }

    async Task LoadThumbnailsAsync()
    {
        // Load thumbnails in batches of 8 to avoid hammering the CDN
        var batches = _allChamps.Chunk(8);
        foreach (var batch in batches)
        {
            await Task.WhenAll(batch.Select(vm => vm.LoadThumbnailAsync(_ddragon)));
        }
    }

    // ── Champion grid ──────────────────────────────────────────────────────
    void ApplyFilter()
    {
        string q      = SearchBox.Text.Trim().ToLower();
        int    filter = FilterCombo.SelectedIndex;

        _filtered = _allChamps.Where(vm =>
        {
            bool matchSearch = q.Length == 0 ||
                               vm.Name.ToLower().Contains(q) ||
                               vm.Key.ToLower().Contains(q);
            bool matchFilter = filter switch
            {
                1 => vm.IsSelected,
                2 => !vm.IsSelected,
                _ => true
            };
            return matchSearch && matchFilter;
        }).ToList();

        RebuildGrid();
        UpdateStatusBar();
    }

    void RebuildGrid()
    {
        ChampWrap.Children.Clear();
        foreach (var vm in _filtered)
        {
            var card = BuildCard(vm);
            ChampWrap.Children.Add(card);
        }
    }

    Border BuildCard(ChampionVM vm)
    {
        var border = new Border
        {
            Width         = 130,
            Margin        = new Thickness(4),
            Background    = (Brush)FindResource("Card"),
            BorderBrush   = (Brush)FindResource("Border"),
            BorderThickness = new Thickness(1),
            CornerRadius  = new CornerRadius(4),
            Cursor        = Cursors.Hand,
            Tag           = vm
        };

        var grid = new Grid();

        // Thumbnail
        var img = new Image { Height = 190, Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Top, Clip = new RectangleGeometry(new System.Windows.Rect(0,0,130,190)) };
        if (vm.Thumbnail != null) img.Source = vm.Thumbnail;
        vm.ThumbnailLoaded += bmp => Dispatcher.Invoke(() => img.Source = bmp);
        grid.Children.Add(img);

        // Placeholder
        var placeholder = new Border { Height = 190, Background = new SolidColorBrush(Color.FromRgb(10,20,32)), VerticalAlignment = VerticalAlignment.Top };
        placeholder.Visibility = vm.Thumbnail == null ? Visibility.Visible : Visibility.Collapsed;
        vm.ThumbnailLoaded += _ => Dispatcher.Invoke(() => placeholder.Visibility = Visibility.Collapsed);
        grid.Children.Add(placeholder);

        // Selected overlay
        var overlay = new Border { Height = 190, VerticalAlignment = VerticalAlignment.Top, Background = new SolidColorBrush(Color.FromArgb(40, 200, 170, 110)) };
        var checkMark = new TextBlock { Text = "✓", FontSize = 24, Foreground = (Brush)FindResource("Gold"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 6, 0) };
        overlay.Child = checkMark;
        overlay.Visibility = vm.IsSelected ? Visibility.Visible : Visibility.Collapsed;
        grid.Children.Add(overlay);

        // Gold border on selected
        void UpdateBorder()
        {
            border.BorderBrush = vm.IsSelected
                ? (Brush)FindResource("GoldDim")
                : (Brush)FindResource("Border");
            overlay.Visibility = vm.IsSelected ? Visibility.Visible : Visibility.Collapsed;
        }

        // Name bar
        var nameBar = new Border { Background = new SolidColorBrush(Color.FromArgb(204, 5, 10, 18)), VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(6, 5, 6, 5) };
        var nameStack = new StackPanel();
        nameStack.Children.Add(new TextBlock { Text = vm.Name, Foreground = (Brush)FindResource("Gold"), FontSize = 11, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        nameBar.Child = nameStack;
        grid.Children.Add(nameBar);

        border.Child = grid;

        // Click = toggle selection
        border.MouseLeftButtonUp += (s, e) =>
        {
            vm.IsSelected = !vm.IsSelected;
            UpdateBorder();
            UpdateStatusBar();
            SyncCollectionFromUI();
        };

        // Right click context menu
        var cm = new ContextMenu();
        var miSkins = new MenuItem { Header = "Ver skins" };
        miSkins.Click += (s, e) => ShowSkinPicker(vm);
        var miAll = new MenuItem { Header = "Seleccionar" };
        miAll.Click += (s, e) => { vm.IsSelected = true; UpdateBorder(); UpdateStatusBar(); SyncCollectionFromUI(); };
        var miNone = new MenuItem { Header = "Deseleccionar" };
        miNone.Click += (s, e) => { vm.IsSelected = false; UpdateBorder(); UpdateStatusBar(); SyncCollectionFromUI(); };
        cm.Items.Add(miSkins); cm.Items.Add(miAll); cm.Items.Add(miNone);
        border.ContextMenu = cm;

        return border;
    }

    void ShowSkinPicker(ChampionVM vm) =>
        new SkinPickerWindow(vm, _settings.GetActiveCollection(), _ddragon).ShowDialog();

    // ── Settings panel (right side) ────────────────────────────────────────
    void BuildRightPanel()
    {
        OnTabChanged(null, null);
    }

    void OnTabChanged(object? s, SelectionChangedEventArgs? e)
    {
        SettingsPanel.Children.Clear();
        int tab = RightTabs.SelectedIndex;
        switch (tab)
        {
            case 0: BuildCollectionsPanel(); break;
            case 1: BuildScreensaverPanel(); break;
            case 2: BuildWallpaperPanel();   break;
        }
    }

    void BuildCollectionsPanel()
    {
        AddSection("COLECCIONES");

        var col = _settings.GetActiveCollection();
        AddLabel($"Colección activa: {col.Name}");

        var list = new ListBox { Height = 160, Margin = new Thickness(0, 4, 0, 8) };
        foreach (var c in _settings.Collections)
        {
            var item = new ListBoxItem { Content = c.Name, Tag = c };
            if (c.Id == _settings.ActiveCollectionId)
                item.IsSelected = true;
            list.Items.Add(item);
        }
        list.SelectionChanged += (s, e) =>
        {
            if (list.SelectedItem is ListBoxItem { Tag: Collection c })
                _settings.ActiveCollectionId = c.Id;
        };
        SettingsPanel.Children.Add(list);

        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var btnNew = MakeButton("+ Nueva colección");
        btnNew.Click += (s, e) =>
        {
            var c = new Collection { Name = $"Colección {_settings.Collections.Count + 1}" };
            _settings.Collections.Add(c);
            _settings.ActiveCollectionId = c.Id;
            OnTabChanged(null, null);
        };
        var btnDel = MakeButton("Eliminar");
        btnDel.Click += (s, e) =>
        {
            var c = _settings.Collections.FirstOrDefault(x => x.Id == _settings.ActiveCollectionId);
            if (c != null && _settings.Collections.Count > 1)
            {
                _settings.Collections.Remove(c);
                _settings.ActiveCollectionId = _settings.Collections[0].Id;
                OnTabChanged(null, null);
            }
        };
        btnRow.Children.Add(btnNew);
        btnRow.Children.Add(btnDel);
        SettingsPanel.Children.Add(btnRow);

        AddSection("OPCIONES DE LA COLECCIÓN");
        var chkAll = new CheckBox { Content = "Añadir nuevos campeones automáticamente", IsChecked = col.IncludeAll, Margin = new Thickness(0, 0, 0, 8) };
        chkAll.Checked   += (s, e) => col.IncludeAll = true;
        chkAll.Unchecked += (s, e) => col.IncludeAll = false;
        SettingsPanel.Children.Add(chkAll);
    }

    void BuildScreensaverPanel()
    {
        AddSection("SCREENSAVER");
        AddLabel("Tiempo por imagen (segundos)");
        var slider = new Slider { Minimum = 5, Maximum = 60, Value = _settings.SlideSeconds, TickFrequency = 5, IsSnapToTickEnabled = true, Margin = new Thickness(0, 4, 0, 0) };
        var sliderLabel = new TextBlock { Text = $"{_settings.SlideSeconds}s", Foreground = (Brush)FindResource("Gold"), Margin = new Thickness(0, 2, 0, 8) };
        slider.ValueChanged += (s, e) => { _settings.SlideSeconds = (int)slider.Value; sliderLabel.Text = $"{_settings.SlideSeconds}s"; };
        SettingsPanel.Children.Add(slider);
        SettingsPanel.Children.Add(sliderLabel);

        var chkName = new CheckBox { Content = "Mostrar nombre del campeón", IsChecked = _settings.ShowChampionName, Margin = new Thickness(0, 0, 0, 4) };
        chkName.Checked   += (s, e) => _settings.ShowChampionName = true;
        chkName.Unchecked += (s, e) => _settings.ShowChampionName = false;
        SettingsPanel.Children.Add(chkName);

        AddSection("TRANSICIÓN");
        var combo = new ComboBox { Margin = new Thickness(0, 4, 0, 0) };
        combo.Items.Add(new ComboBoxItem { Content = "Fundido (Fade)" });
        combo.Items.Add(new ComboBoxItem { Content = "Deslizamiento (Slide)" });
        combo.SelectedIndex = _settings.TransitionEffect == "Slide" ? 1 : 0;
        combo.SelectionChanged += (s, e) => _settings.TransitionEffect = combo.SelectedIndex == 1 ? "Slide" : "Fade";
        SettingsPanel.Children.Add(combo);

        AddSection("REGISTRO EN WINDOWS");
        var chkReg = new CheckBox { Content = "Registrar como protector de pantalla del sistema", Margin = new Thickness(0, 0, 0, 4) };
        chkReg.Click += (s, e) => RegisterScreensaver();
        SettingsPanel.Children.Add(chkReg);
    }

    void BuildWallpaperPanel()
    {
        AddSection("FONDO DE ESCRITORIO");
        var chkWp = new CheckBox { Content = "Activar rotación automática", IsChecked = _settings.WallpaperEnabled, Margin = new Thickness(0, 0, 0, 8) };
        chkWp.Checked   += (s, e) => { _settings.WallpaperEnabled = true;  _wallpaper.UpdateSettings(_settings); };
        chkWp.Unchecked += (s, e) => { _settings.WallpaperEnabled = false; _wallpaper.UpdateSettings(_settings); };
        SettingsPanel.Children.Add(chkWp);

        AddLabel("Cambiar fondo cada:");
        var intervals = new[] { ("5 minutos",5), ("15 minutos",15), ("30 minutos",30), ("1 hora",60), ("2 horas",120), ("4 horas",240) };
        var combo = new ComboBox { Margin = new Thickness(0, 4, 0, 8) };
        foreach (var (label, _) in intervals) combo.Items.Add(new ComboBoxItem { Content = label });
        int selIdx = Array.FindIndex(intervals, x => x.Item2 == _settings.WallpaperMinutes);
        combo.SelectedIndex = selIdx < 0 ? 2 : selIdx;
        combo.SelectionChanged += (s, e) => _settings.WallpaperMinutes = intervals[combo.SelectedIndex].Item2;
        SettingsPanel.Children.Add(combo);

        AddSection("AJUSTE DE IMAGEN");
        var fitCombo = new ComboBox { Margin = new Thickness(0, 4, 0, 8) };
        foreach (var f in new[]{"Fill","Fit","Stretch","Center","Tile","Span"})
            fitCombo.Items.Add(new ComboBoxItem { Content = f });
        fitCombo.SelectedIndex = new[]{"Fill","Fit","Stretch","Center","Tile","Span"}.ToList().IndexOf(_settings.WallpaperFit);
        if (fitCombo.SelectedIndex < 0) fitCombo.SelectedIndex = 0;
        fitCombo.SelectionChanged += (s, e) => _settings.WallpaperFit = fitCombo.SelectedItem?.ToString() ?? "Fill";
        SettingsPanel.Children.Add(fitCombo);

        var btnNow = MakeButton("🖼  Cambiar fondo ahora");
        btnNow.Margin = new Thickness(0, 8, 0, 0);
        btnNow.Click += async (s, e) => { SyncCollectionFromUI(); await _wallpaper.ChangeWallpaperAsync(); };
        SettingsPanel.Children.Add(btnNow);
    }

    // ── Helpers ────────────────────────────────────────────────────────────
    void AddSection(string text)
    {
        SettingsPanel.Children.Add(new Separator());
        SettingsPanel.Children.Add(new TextBlock { Text = text, Foreground = (Brush)FindResource("GoldDim"), FontSize = 10, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
    }

    void AddLabel(string text) =>
        SettingsPanel.Children.Add(new TextBlock { Text = text, Foreground = (Brush)FindResource("TextDim"), FontSize = 11, Margin = new Thickness(0, 0, 0, 2) });

    Button MakeButton(string text)
    {
        var b = new Button { Content = text, Style = (Style)FindResource("GoldButton"), Margin = new Thickness(0, 0, 6, 0) };
        return b;
    }

    void UpdateStatusBar()
    {
        int sel   = _allChamps.Count(v => v.IsSelected);
        int total = _allChamps.Count;
        StatusBar.Text = $"{sel} de {total} campeones seleccionados  ·  mostrando {_filtered.Count}";
    }

    void SyncCollectionFromUI()
    {
        var col = _settings.GetActiveCollection();
        col.SkinIds.Clear();
        foreach (var vm in _allChamps.Where(v => v.IsSelected))
            col.AddSkin(vm.Key, 0);
    }

    // ── Event handlers ─────────────────────────────────────────────────────
    void SearchBox_KeyUp(object s, KeyEventArgs e) => ApplyFilter();
    void FilterCombo_Changed(object s, SelectionChangedEventArgs e) => ApplyFilter();
    void SelectAll_Click(object s, RoutedEventArgs e)  { _allChamps.ForEach(v => v.IsSelected = true);  RebuildGrid(); UpdateStatusBar(); SyncCollectionFromUI(); }
    void SelectNone_Click(object s, RoutedEventArgs e) { _allChamps.ForEach(v => v.IsSelected = false); RebuildGrid(); UpdateStatusBar(); SyncCollectionFromUI(); }

    void ViewSkins_Click(object s, RoutedEventArgs e)     { if (((MenuItem)s).Tag is ChampionVM vm) ShowSkinPicker(vm); }
    void SelectAllSkins_Click(object s, RoutedEventArgs e) { if (((MenuItem)s).Tag is ChampionVM vm) vm.IsSelected = true; RebuildGrid(); UpdateStatusBar(); }
    void DeselectChamp_Click(object s, RoutedEventArgs e)  { if (((MenuItem)s).Tag is ChampionVM vm) vm.IsSelected = false; RebuildGrid(); UpdateStatusBar(); }

    void Save_Click(object s, RoutedEventArgs e)
    {
        SyncCollectionFromUI();
        ConfigService.Save(_settings);
        SaveStatus.Text = $"✓ Guardado — {_settings.GetActiveCollection().SkinIds.Count} entradas";
    }

    void TestScreensaver_Click(object s, RoutedEventArgs e)
    {
        SyncCollectionFromUI();
        new ScreensaverWindow(System.Drawing.Rectangle.Empty).ShowDialog();
    }

    void RegisterScreensaver()
    {
        try
        {
            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location.Replace(".dll", ".exe");
            Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "SCRNSAVE.EXE", exe);
            Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "ScreenSaveActive", "1");
            SaveStatus.Text = "✓ Screensaver registrado en el sistema";
        }
        catch (Exception ex) { SaveStatus.Text = $"Error: {ex.Message}"; }
    }

    void OnClosing(object? s, System.ComponentModel.CancelEventArgs e)
    {
        if (_settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _wallpaper.Dispose();
        base.OnClosed(e);
    }
}
