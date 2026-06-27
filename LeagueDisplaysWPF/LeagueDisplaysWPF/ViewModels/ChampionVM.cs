using LeagueDisplaysWPF.Models;
using LeagueDisplaysWPF.Services;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace LeagueDisplaysWPF.ViewModels;

public class ChampionVM : INotifyPropertyChanged
{
    public Champion   Champion   { get; }
    public string     Key        => Champion.Key;
    public string     Name       => Champion.Name;

    public event Action<BitmapImage>? ThumbnailLoaded;

    BitmapImage? _thumbnail;
    public BitmapImage? Thumbnail
    {
        get => _thumbnail;
        private set { _thumbnail = value; OnPropertyChanged(); }
    }

    bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); OnPropertyChanged(nameof(SelectedSkinCount)); }
    }

    bool _isLoadingThumb = true;
    public bool IsLoadingThumb
    {
        get => _isLoadingThumb;
        private set { _isLoadingThumb = value; OnPropertyChanged(); }
    }

    public string SelectedSkinCount =>
        Champion.Skins.Count > 0
            ? $"{Champion.Skins.Count(s => IsSelected)} skin(s)"
            : "";

    public bool HasManySkins => Champion.Skins.Count > 1;
    public string SkinCountText => Champion.Skins.Count > 0 ? $"{Champion.Skins.Count} skins" : "";

    public ChampionVM(Champion champion, Collection activeCollection)
    {
        Champion    = champion;
        _isSelected = activeCollection.IncludeAll || activeCollection.ContainsSkin(champion.Key, 0);
    }

    public async Task LoadThumbnailAsync(DataDragonService ddragon)
    {
        // Also fetch skins if not loaded
        if (Champion.Skins.Count == 0)
        {
            var skins = await ddragon.FetchSkinsAsync(Key);
            Champion.Skins.AddRange(skins);
        }

        var bmp = await ddragon.GetThumbnailAsync(Key, 0);
        if (bmp != null)
        {
            Thumbnail = bmp;
            IsLoadingThumb = false;
            ThumbnailLoaded?.Invoke(bmp);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
