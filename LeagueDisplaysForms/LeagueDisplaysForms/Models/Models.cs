namespace LeagueDisplaysForms.Models;

public class Champion
{
    public string      Key   { get; set; } = "";
    public string      Name  { get; set; } = "";
    public List<Skin>  Skins { get; set; } = new();
}

public class Skin
{
    public string ChampKey     { get; set; } = "";
    public int    Num          { get; set; }
    public string Name         { get; set; } = "default";
    public int    SkinLineId   { get; set; } = 0;
    public string SkinLineName { get; set; } = "";

    public string SplashUrl   => $"https://ddragon.leagueoflegends.com/cdn/img/champion/splash/{ChampKey}_{Num}.jpg";
    public string LoadingUrl  => $"https://ddragon.leagueoflegends.com/cdn/img/champion/loading/{ChampKey}_{Num}.jpg";
    // "default" is the placeholder name DDragon assigns to the base skin.
    // When Name has a real value (e.g. a champion name set programmatically), show it instead.
    public string DisplayName => (Num == 0 && (Name == "default" || Name == "Default")) ? "Default" : Name;
}

public class SkinLine
{
    public int        Id    { get; set; }
    public string     Name  { get; set; } = "";
    public List<Skin> Skins { get; set; } = new();
}

public class Collection
{
    public string       Id         { get; set; } = Guid.NewGuid().ToString();
    public string       Name       { get; set; } = "Nueva colección";
    public List<string> SkinIds    { get; set; } = new();   // "Key_Num"
    public bool         IncludeAll { get; set; } = true;

    public bool ContainsSkin(string key, int num) => SkinIds.Contains($"{key}_{num}");
    public void AddSkin(string key, int num)      { var id = $"{key}_{num}"; if (!SkinIds.Contains(id)) SkinIds.Add(id); }
    public void RemoveSkin(string key, int num)   => SkinIds.Remove($"{key}_{num}");
}

public class AppSettings
{
    public string           ActiveCollectionId { get; set; } = "";
    public int              SlideSeconds       { get; set; } = 10;
    public bool             ShowChampName      { get; set; } = true;
    public string           Transition         { get; set; } = "Fade";
    public bool             WallpaperEnabled   { get; set; } = false;
    public int              WallpaperMinutes   { get; set; } = 30;
    public string           WallpaperFit       { get; set; } = "Fill";
    public bool             WallpaperRandom    { get; set; } = true;
    public bool             MinimizeToTray     { get; set; } = true;
    public List<string>     AnimatedSkinIds    { get; set; } = new();   // "Key_Num" selected in FONDOS tab
    public List<Collection> Collections        { get; set; } = new();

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
