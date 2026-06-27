namespace LeagueDisplaysWPF.Models;

public class Champion
{
    public string Key  { get; set; } = "";   // DDragon key, e.g. "Ahri"
    public string Name { get; set; } = "";   // Display name, e.g. "Ahri"
    public List<Skin> Skins { get; set; } = new();
}

public class Skin
{
    public int    Num  { get; set; }
    public string Name { get; set; } = "";

    public string SplashUrl  => $"https://ddragon.leagueoflegends.com/cdn/img/champion/splash/{ChampKey}_{Num}.jpg";
    public string LoadingUrl => $"https://ddragon.leagueoflegends.com/cdn/img/champion/loading/{ChampKey}_{Num}.jpg";

    // Set by DataDragonService after construction
    public string ChampKey { get; set; } = "";
}
