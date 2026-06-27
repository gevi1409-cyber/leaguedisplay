using LeagueDisplaysWPF.Models;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace LeagueDisplaysWPF.Services;

public class DataDragonService
{
    public string         Version   { get; private set; } = "16.11.1";
    public List<Champion> Champions { get; private set; } = new();

    static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };
    const string Base = "https://ddragon.leagueoflegends.com";

    // ── Init: fetch version + champion list ───────────────────────────────
    public async Task InitAsync()
    {
        try
        {
            // Latest version
            var versJson = await _http.GetStringAsync($"{Base}/api/versions.json");
            var versions = JsonSerializer.Deserialize<string[]>(versJson);
            if (versions?.Length > 0) Version = versions[0];

            // Champion list
            var champJson = await _http.GetStringAsync($"{Base}/cdn/{Version}/data/en_US/champion.json");
            using var doc = JsonDocument.Parse(champJson);
            var data = doc.RootElement.GetProperty("data");

            foreach (var prop in data.EnumerateObject())
            {
                var champ = new Champion
                {
                    Key  = prop.Name,
                    Name = prop.Value.GetProperty("name").GetString() ?? prop.Name
                };
                Champions.Add(champ);
            }

            Champions.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            // Offline fallback – use hardcoded list
            Champions = GetFallbackChampions();
        }
    }

    // ── Fetch skins for a single champion ─────────────────────────────────
    public async Task<List<Skin>> FetchSkinsAsync(string champKey)
    {
        try
        {
            var json = await _http.GetStringAsync($"{Base}/cdn/{Version}/data/en_US/champion/{champKey}.json");
            using var doc = JsonDocument.Parse(json);
            var skins = doc.RootElement
                .GetProperty("data")
                .GetProperty(champKey)
                .GetProperty("skins");

            return skins.EnumerateArray().Select(s => new Skin
            {
                ChampKey = champKey,
                Num      = s.GetProperty("num").GetInt32(),
                Name     = s.GetProperty("name").GetString() ?? "default"
            }).ToList();
        }
        catch { return new List<Skin> { new() { ChampKey = champKey, Num = 0, Name = "default" } }; }
    }

    // ── Async thumbnail loading (with local cache) ─────────────────────────
    public async Task<BitmapImage?> GetThumbnailAsync(string champKey, int skinNum)
    {
        var cachePath = ConfigService.GetThumbnailPath(champKey, skinNum);

        // Return from cache if exists
        if (File.Exists(cachePath))
            return LoadBitmap(cachePath);

        // Download loading screen art (308×560) – good thumbnail size
        var url = $"{Base}/cdn/img/champion/loading/{champKey}_{skinNum}.jpg";
        try
        {
            var bytes = await _http.GetByteArrayAsync(url);
            await File.WriteAllBytesAsync(cachePath, bytes);
            return LoadBitmap(cachePath);
        }
        catch { return null; }
    }

    static BitmapImage LoadBitmap(string path)
    {
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption  = BitmapCacheOption.OnLoad;
        bmp.UriSource    = new Uri(path, UriKind.Absolute);
        bmp.DecodePixelWidth = 154; // half size for memory efficiency
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }

    // ── Splash art URL (full res) ─────────────────────────────────────────
    public static string GetSplashUrl(string champKey, int skinNum)
        => $"{Base}/cdn/img/champion/splash/{champKey}_{skinNum}.jpg";

    // ── Public static access for screensaver (no service instance needed) ─
    public static List<Champion> GetFallbackPublic() => GetFallbackChampions();

    // ── Offline fallback champion list ────────────────────────────────────
    static List<Champion> GetFallbackChampions() =>
    [
        new(){Key="Aatrox",Name="Aatrox"},new(){Key="Ahri",Name="Ahri"},new(){Key="Akali",Name="Akali"},
        new(){Key="Akshan",Name="Akshan"},new(){Key="Alistar",Name="Alistar"},new(){Key="Ambessa",Name="Ambessa"},
        new(){Key="Amumu",Name="Amumu"},new(){Key="Anivia",Name="Anivia"},new(){Key="Annie",Name="Annie"},
        new(){Key="Aphelios",Name="Aphelios"},new(){Key="Ashe",Name="Ashe"},new(){Key="AurelionSol",Name="Aurelion Sol"},
        new(){Key="Aurora",Name="Aurora"},new(){Key="Azir",Name="Azir"},new(){Key="Bard",Name="Bard"},
        new(){Key="Belveth",Name="Bel'Veth"},new(){Key="Blitzcrank",Name="Blitzcrank"},new(){Key="Brand",Name="Brand"},
        new(){Key="Braum",Name="Braum"},new(){Key="Briar",Name="Briar"},new(){Key="Caitlyn",Name="Caitlyn"},
        new(){Key="Camille",Name="Camille"},new(){Key="Cassiopeia",Name="Cassiopeia"},new(){Key="Chogath",Name="Cho'Gath"},
        new(){Key="Corki",Name="Corki"},new(){Key="Darius",Name="Darius"},new(){Key="Diana",Name="Diana"},
        new(){Key="Draven",Name="Draven"},new(){Key="DrMundo",Name="Dr. Mundo"},new(){Key="Ekko",Name="Ekko"},
        new(){Key="Elise",Name="Elise"},new(){Key="Evelynn",Name="Evelynn"},new(){Key="Ezreal",Name="Ezreal"},
        new(){Key="Fiddlesticks",Name="Fiddlesticks"},new(){Key="Fiora",Name="Fiora"},new(){Key="Fizz",Name="Fizz"},
        new(){Key="Galio",Name="Galio"},new(){Key="Gangplank",Name="Gangplank"},new(){Key="Garen",Name="Garen"},
        new(){Key="Gnar",Name="Gnar"},new(){Key="Gragas",Name="Gragas"},new(){Key="Graves",Name="Graves"},
        new(){Key="Gwen",Name="Gwen"},new(){Key="Hecarim",Name="Hecarim"},new(){Key="Heimerdinger",Name="Heimerdinger"},
        new(){Key="Hwei",Name="Hwei"},new(){Key="Illaoi",Name="Illaoi"},new(){Key="Irelia",Name="Irelia"},
        new(){Key="Ivern",Name="Ivern"},new(){Key="Janna",Name="Janna"},new(){Key="JarvanIV",Name="Jarvan IV"},
        new(){Key="Jax",Name="Jax"},new(){Key="Jayce",Name="Jayce"},new(){Key="Jhin",Name="Jhin"},
        new(){Key="Jinx",Name="Jinx"},new(){Key="KSante",Name="K'Sante"},new(){Key="Kaisa",Name="Kai'Sa"},
        new(){Key="Kalista",Name="Kalista"},new(){Key="Karma",Name="Karma"},new(){Key="Karthus",Name="Karthus"},
        new(){Key="Kassadin",Name="Kassadin"},new(){Key="Katarina",Name="Katarina"},new(){Key="Kayle",Name="Kayle"},
        new(){Key="Kayn",Name="Kayn"},new(){Key="Kennen",Name="Kennen"},new(){Key="Khazix",Name="Kha'Zix"},
        new(){Key="Kindred",Name="Kindred"},new(){Key="Kled",Name="Kled"},new(){Key="KogMaw",Name="Kog'Maw"},
        new(){Key="Leblanc",Name="LeBlanc"},new(){Key="LeeSin",Name="Lee Sin"},new(){Key="Leona",Name="Leona"},
        new(){Key="Lillia",Name="Lillia"},new(){Key="Lissandra",Name="Lissandra"},new(){Key="Lucian",Name="Lucian"},
        new(){Key="Lulu",Name="Lulu"},new(){Key="Lux",Name="Lux"},new(){Key="Malphite",Name="Malphite"},
        new(){Key="Malzahar",Name="Malzahar"},new(){Key="Maokai",Name="Maokai"},new(){Key="MasterYi",Name="Master Yi"},
        new(){Key="Mel",Name="Mel"},new(){Key="Milio",Name="Milio"},new(){Key="MissFortune",Name="Miss Fortune"},
        new(){Key="MonkeyKing",Name="Wukong"},new(){Key="Mordekaiser",Name="Mordekaiser"},new(){Key="Morgana",Name="Morgana"},
        new(){Key="Naafiri",Name="Naafiri"},new(){Key="Nami",Name="Nami"},new(){Key="Nasus",Name="Nasus"},
        new(){Key="Nautilus",Name="Nautilus"},new(){Key="Neeko",Name="Neeko"},new(){Key="Nidalee",Name="Nidalee"},
        new(){Key="Nilah",Name="Nilah"},new(){Key="Nocturne",Name="Nocturne"},new(){Key="Nunu",Name="Nunu"},
        new(){Key="Olaf",Name="Olaf"},new(){Key="Orianna",Name="Orianna"},new(){Key="Ornn",Name="Ornn"},
        new(){Key="Pantheon",Name="Pantheon"},new(){Key="Poppy",Name="Poppy"},new(){Key="Pyke",Name="Pyke"},
        new(){Key="Qiyana",Name="Qiyana"},new(){Key="Quinn",Name="Quinn"},new(){Key="Rakan",Name="Rakan"},
        new(){Key="Rammus",Name="Rammus"},new(){Key="RekSai",Name="Rek'Sai"},new(){Key="Rell",Name="Rell"},
        new(){Key="Renata",Name="Renata Glasc"},new(){Key="Renekton",Name="Renekton"},new(){Key="Rengar",Name="Rengar"},
        new(){Key="Riven",Name="Riven"},new(){Key="Rumble",Name="Rumble"},new(){Key="Ryze",Name="Ryze"},
        new(){Key="Samira",Name="Samira"},new(){Key="Sejuani",Name="Sejuani"},new(){Key="Senna",Name="Senna"},
        new(){Key="Seraphine",Name="Seraphine"},new(){Key="Sett",Name="Sett"},new(){Key="Shaco",Name="Shaco"},
        new(){Key="Shen",Name="Shen"},new(){Key="Shyvana",Name="Shyvana"},new(){Key="Singed",Name="Singed"},
        new(){Key="Sion",Name="Sion"},new(){Key="Sivir",Name="Sivir"},new(){Key="Skarner",Name="Skarner"},
        new(){Key="Smolder",Name="Smolder"},new(){Key="Sona",Name="Sona"},new(){Key="Soraka",Name="Soraka"},
        new(){Key="Swain",Name="Swain"},new(){Key="Sylas",Name="Sylas"},new(){Key="Syndra",Name="Syndra"},
        new(){Key="TahmKench",Name="Tahm Kench"},new(){Key="Taliyah",Name="Taliyah"},new(){Key="Talon",Name="Talon"},
        new(){Key="Taric",Name="Taric"},new(){Key="Teemo",Name="Teemo"},new(){Key="Thresh",Name="Thresh"},
        new(){Key="Tristana",Name="Tristana"},new(){Key="Trundle",Name="Trundle"},new(){Key="Tryndamere",Name="Tryndamere"},
        new(){Key="TwistedFate",Name="Twisted Fate"},new(){Key="Twitch",Name="Twitch"},new(){Key="Udyr",Name="Udyr"},
        new(){Key="Urgot",Name="Urgot"},new(){Key="Varus",Name="Varus"},new(){Key="Vayne",Name="Vayne"},
        new(){Key="Veigar",Name="Veigar"},new(){Key="Velkoz",Name="Vel'Koz"},new(){Key="Vex",Name="Vex"},
        new(){Key="Vi",Name="Vi"},new(){Key="Viego",Name="Viego"},new(){Key="Viktor",Name="Viktor"},
        new(){Key="Vladimir",Name="Vladimir"},new(){Key="Volibear",Name="Volibear"},new(){Key="Warwick",Name="Warwick"},
        new(){Key="Xayah",Name="Xayah"},new(){Key="Xerath",Name="Xerath"},new(){Key="XinZhao",Name="Xin Zhao"},
        new(){Key="Yasuo",Name="Yasuo"},new(){Key="Yone",Name="Yone"},new(){Key="Yorick",Name="Yorick"},
        new(){Key="Yuumi",Name="Yuumi"},new(){Key="Zac",Name="Zac"},new(){Key="Zed",Name="Zed"},
        new(){Key="Zeri",Name="Zeri"},new(){Key="Ziggs",Name="Ziggs"},new(){Key="Zilean",Name="Zilean"},
        new(){Key="Zoe",Name="Zoe"},new(){Key="Zyra",Name="Zyra"}
    ];
}
