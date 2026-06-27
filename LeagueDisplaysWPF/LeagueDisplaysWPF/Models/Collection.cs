namespace LeagueDisplaysWPF.Models;

/// <summary>
/// A named playlist of selected skins shown in screensaver / wallpaper.
/// </summary>
public class Collection
{
    public string       Id          { get; set; } = Guid.NewGuid().ToString();
    public string       Name        { get; set; } = "Nueva colección";
    public List<string> SkinIds     { get; set; } = new();   // "ChampKey_SkinNum"
    public bool         IncludeAll  { get; set; } = true;    // if true, add new skins automatically
    public DateTime     CreatedAt   { get; set; } = DateTime.Now;

    // Helpers
    public bool ContainsSkin(string champKey, int skinNum)
        => SkinIds.Contains($"{champKey}_{skinNum}");

    public void AddSkin(string champKey, int skinNum)
    {
        var id = $"{champKey}_{skinNum}";
        if (!SkinIds.Contains(id)) SkinIds.Add(id);
    }

    public void RemoveSkin(string champKey, int skinNum)
        => SkinIds.Remove($"{champKey}_{skinNum}");
}
