namespace LeagueDisplaysWPF.Models;

public class AppSettings
{
    // Active collection used by screensaver + wallpaper
    public string  ActiveCollectionId  { get; set; } = "";

    // Screensaver
    public int     SlideSeconds        { get; set; } = 10;
    public bool    ShowChampionName    { get; set; } = true;
    public string  TransitionEffect    { get; set; } = "Fade"; // Fade | Slide

    // Wallpaper rotation
    public bool    WallpaperEnabled    { get; set; } = false;
    public int     WallpaperMinutes    { get; set; } = 30;
    public string  WallpaperFit        { get; set; } = "Fill"; // Fill | Fit | Stretch | Center | Tile | Span

    // Collections
    public List<Collection> Collections { get; set; } = new();

    // App
    public string  LastVersion         { get; set; } = "1.0.0";
    public bool    StartWithWindows    { get; set; } = false;
    public bool    MinimizeToTray      { get; set; } = true;

    // Returns the active collection or creates a default "All Champions" one
    public Collection GetActiveCollection()
    {
        var col = Collections.FirstOrDefault(c => c.Id == ActiveCollectionId);
        if (col == null)
        {
            col = new Collection { Name = "Todos los campeones", IncludeAll = true };
            Collections.Insert(0, col);
            ActiveCollectionId = col.Id;
        }
        return col;
    }
}
