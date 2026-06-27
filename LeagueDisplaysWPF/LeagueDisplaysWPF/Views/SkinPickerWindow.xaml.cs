using LeagueDisplaysWPF.Models;
using LeagueDisplaysWPF.Services;
using LeagueDisplaysWPF.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LeagueDisplaysWPF.Views;

public partial class SkinPickerWindow : Window
{
    readonly ChampionVM        _vm;
    readonly Collection        _col;
    readonly DataDragonService _ddragon;
    readonly List<SkinCardState> _cards = new();

    record SkinCardState(Skin Skin, Border Card, ref bool Selected);

    class SkinState
    {
        public Skin   Skin     { get; init; } = null!;
        public Border Card     { get; init; } = null!;
        public bool   Selected { get; set;  }
    }

    readonly List<SkinState> _states = new();

    public SkinPickerWindow(ChampionVM vm, Collection col, DataDragonService ddragon)
    {
        InitializeComponent();
        _vm      = vm;
        _col     = col;
        _ddragon = ddragon;
        TitleLabel.Text = vm.Name.ToUpper() + " — SKINS";
        Loaded += OnLoaded;
    }

    async void OnLoaded(object s, RoutedEventArgs e)
    {
        if (_vm.Champion.Skins.Count == 0)
        {
            var skins = await _ddragon.FetchSkinsAsync(_vm.Key);
            _vm.Champion.Skins.AddRange(skins);
        }

        foreach (var skin in _vm.Champion.Skins)
        {
            var card = BuildSkinCard(skin);
            SkinWrap.Children.Add(card.Card);
            _states.Add(card);
        }

        // Load thumbnails
        foreach (var state in _states)
        {
            _ = LoadSkinThumb(state.Skin, state.Card);
        }
    }

    async Task LoadSkinThumb(Skin skin, Border card)
    {
        var bmp = await _ddragon.GetThumbnailAsync(skin.ChampKey, skin.Num);
        if (bmp == null) return;
        Dispatcher.Invoke(() =>
        {
            if (card.Child is Grid g && g.Children[0] is Image img)
                img.Source = bmp;
        });
    }

    SkinState BuildSkinCard(Skin skin)
    {
        bool isSelected = _col.ContainsSkin(skin.ChampKey, skin.Num) || _col.IncludeAll;

        var grid = new Grid();

        var img = new Image { Height = 180, Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Top };
        grid.Children.Add(img);

        var overlay = new Border
        {
            Height = 180, VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidColorBrush(Color.FromArgb(50, 200, 170, 110)),
            Visibility = isSelected ? Visibility.Visible : Visibility.Collapsed
        };
        var tick = new TextBlock { Text = "✓", FontSize = 22, Foreground = new SolidColorBrush(Color.FromRgb(200, 170, 110)), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 6, 0) };
        overlay.Child = tick;
        grid.Children.Add(overlay);

        var nameBar = new Border { Background = new SolidColorBrush(Color.FromArgb(204, 5, 10, 18)), VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(5, 4, 5, 4) };
        nameBar.Child = new TextBlock { Text = skin.Name == "default" ? "Default" : skin.Name, Foreground = new SolidColorBrush(Color.FromRgb(200, 170, 110)), FontSize = 10, TextTrimming = TextTrimming.CharacterEllipsis };
        grid.Children.Add(nameBar);

        var card = new Border
        {
            Width = 108, Margin = new Thickness(4),
            Background = new SolidColorBrush(Color.FromRgb(12, 20, 32)),
            BorderBrush = new SolidColorBrush(isSelected ? Color.FromRgb(100, 85, 55) : Color.FromRgb(30, 45, 61)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
            Cursor = System.Windows.Input.Cursors.Hand,
            Child = grid
        };

        var state = new SkinState { Skin = skin, Card = card, Selected = isSelected };

        card.MouseLeftButtonUp += (s, e) =>
        {
            state.Selected = !state.Selected;
            overlay.Visibility = state.Selected ? Visibility.Visible : Visibility.Collapsed;
            card.BorderBrush = new SolidColorBrush(state.Selected
                ? Color.FromRgb(100, 85, 55)
                : Color.FromRgb(30, 45, 61));
        };

        return state;
    }

    void SelAll_Click(object s, RoutedEventArgs e)  { foreach (var st in _states) { st.Selected = true;  UpdateCard(st); } }
    void SelNone_Click(object s, RoutedEventArgs e) { foreach (var st in _states) { st.Selected = false; UpdateCard(st); } }

    void UpdateCard(SkinState st)
    {
        if (st.Card.Child is not Grid g) return;
        if (g.Children.Count > 1 && g.Children[1] is Border ov)
            ov.Visibility = st.Selected ? Visibility.Visible : Visibility.Collapsed;
        st.Card.BorderBrush = new SolidColorBrush(st.Selected ? Color.FromRgb(100, 85, 55) : Color.FromRgb(30, 45, 61));
    }

    void Apply_Click(object s, RoutedEventArgs e)
    {
        if (!_col.IncludeAll)
        {
            foreach (var st in _states)
            {
                if (st.Selected)
                    _col.AddSkin(st.Skin.ChampKey, st.Skin.Num);
                else
                    _col.RemoveSkin(st.Skin.ChampKey, st.Skin.Num);
            }
        }
        _vm.IsSelected = _states.Any(s => s.Selected);
        Close();
    }
}
