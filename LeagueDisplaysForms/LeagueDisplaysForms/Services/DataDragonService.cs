using LeagueDisplaysForms.Models;
using System.Net.Http;
using System.Text.Json;

namespace LeagueDisplaysForms.Services;

public class DataDragonService : IDisposable
{
    public string         Version   { get; private set; } = "16.11.1";
    public List<Champion> Champions { get; private set; } = new();

    public event Action<string>? VersionUpdated;   // fires when DDragon releases a new patch

    static readonly HttpClient _http    = new() { Timeout = TimeSpan.FromSeconds(15) };
    const  string              Base     = "https://ddragon.leagueoflegends.com";

    // ── In-memory image cache shared across all instances ─────────────────────
    static readonly Dictionary<string, Image> _memCache = new();
    static readonly object                    _cacheLock = new();

    System.Threading.Timer? _versionTimer;

    // ── Init ──────────────────────────────────────────────────────────────────
    public void InitSync()
    {
        Champions = GetFallbackChampions();
        Task.Run(async () =>
        {
            try
            {
                var verJson = await _http.GetStringAsync($"{Base}/api/versions.json");
                var vers    = JsonSerializer.Deserialize<string[]>(verJson);
                if (vers?.Length > 0) Version = vers[0];
            }
            catch { }
        });
    }

    // ── Preload all disk-cached thumbnails into RAM ───────────────────────────
    public static async Task PreloadCacheAsync(Action<int, int>? progress = null)
    {
        await Task.Run(() =>
        {
            var dir = ConfigService.ThumbnailDir;
            if (!Directory.Exists(dir)) return;
            var files = Directory.GetFiles(dir, "*.jpg");
            int total = files.Length;
            for (int i = 0; i < total; i++)
            {
                var file = files[i];
                if (new FileInfo(file).Length < MinThumbnailBytes)
                {
                    try { File.Delete(file); } catch { }
                    progress?.Invoke(i + 1, total);
                    continue;
                }
                var name = Path.GetFileNameWithoutExtension(file);
                lock (_cacheLock) { if (_memCache.ContainsKey(name)) { progress?.Invoke(i + 1, total); continue; } }
                try
                {
                    var img = Image.FromFile(file);
                    lock (_cacheLock) { _memCache[name] = img; }
                }
                catch { try { File.Delete(file); } catch { } }
                progress?.Invoke(i + 1, total);
            }
        });
    }

    // Chroma loading art is a tiny solid-colour swatch (typically 2–7 KB).
    // Real skin art is 30–300 KB. Anything below this threshold is discarded.
    const int MinThumbnailBytes = 8_000;

    // ── Thumbnail: memory → disk → network ───────────────────────────────────
    public async Task<Image?> GetThumbnailAsync(string key, int num)
    {
        var cacheKey = $"{key}_{num}";

        lock (_cacheLock) { if (_memCache.TryGetValue(cacheKey, out var m)) return m; }

        var path = ConfigService.ThumbnailPath(key, num);
        if (File.Exists(path))
        {
            // Delete and re-download if it looks like a cached chroma swatch
            if (new FileInfo(path).Length < MinThumbnailBytes)
                try { File.Delete(path); } catch { }
            else
            {
                try
                {
                    var img = Image.FromFile(path);
                    lock (_cacheLock) { _memCache[cacheKey] = img; }
                    return img;
                }
                catch { try { File.Delete(path); } catch { } }
            }
        }

        foreach (var url in new[]
        {
            $"{Base}/cdn/img/champion/loading/{key}_{num}.jpg",
            $"{Base}/cdn/img/champion/splash/{key}_{num}.jpg"
        })
        {
            try
            {
                var bytes = await _http.GetByteArrayAsync(url);
                // Skip chroma swatches — their loading art is a tiny coloured silhouette
                if (bytes.Length < MinThumbnailBytes) continue;
                await File.WriteAllBytesAsync(path, bytes);
                var img = Image.FromStream(new MemoryStream(bytes));
                lock (_cacheLock) { _memCache[cacheKey] = img; }
                return img;
            }
            catch { }
        }
        return null;
    }

    // ── Fetch skins for one champion (extracts skinLine metadata) ─────────────
    public async Task<List<Skin>> FetchSkinsAsync(string key)
    {
        try
        {
            var json = await _http.GetStringAsync($"{Base}/cdn/{Version}/data/en_US/champion/{key}.json");
            using var doc = JsonDocument.Parse(json);
            var all = doc.RootElement
                .GetProperty("data").GetProperty(key).GetProperty("skins")
                .EnumerateArray()
                .Select(s =>
                {
                    int lineId = 0; string lineName = "";
                    if (s.TryGetProperty("skinLines", out var linesEl) &&
                        linesEl.ValueKind == JsonValueKind.Array)
                    {
                        var first = linesEl.EnumerateArray().FirstOrDefault();
                        if (first.ValueKind != JsonValueKind.Undefined)
                            lineId = first.GetProperty("id").GetInt32();
                            // DDragon skinLines only contain {id}, no name — resolved via CommunityDragon later
                    }
                    return new Skin
                    {
                        ChampKey     = key,
                        Num          = s.GetProperty("num").GetInt32(),
                        Name         = s.GetProperty("name").GetString() ?? "default",
                        SkinLineId   = lineId,
                        SkinLineName = lineName,
                    };
                })
                .OrderBy(s => s.Num)
                .ToList();

            // Build set of "base" skin names — non-parenthetical names (real skins, not chromas).
            // Chromas appear in DDragon as separate entries named "Base Skin (Color Variant)".
            // Prestige editions are NOT chromas, e.g. "Star Guardian Ahri (Prestige Edition)".
            var baseNames = all
                .Where(s => s.Num > 0 && !s.Name.Contains('('))
                .Select(s => s.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return all.Where(s =>
            {
                // Always keep the default skin
                if (s.Num == 0) return seen.Add(s.Name);
                // Drop exact-name duplicates (original dupe-chroma fix)
                if (!seen.Add(s.Name)) return false;
                // Drop "Base Name (Color Variant)" chromas
                int paren = s.Name.IndexOf('(');
                if (paren > 0)
                {
                    var basePart = s.Name[..paren].TrimEnd();
                    if (baseNames.Contains(basePart))
                    {
                        // Keep only Prestige editions — not colour chromas
                        var suffix = s.Name[(paren + 1)..].TrimEnd(')').Trim();
                        return suffix.Contains("Prestige", StringComparison.OrdinalIgnoreCase);
                    }
                }
                return true;
            }).ToList();
        }
        catch { return new() { new() { ChampKey = key, Num = 0, Name = "default" } }; }
    }

    // ── Fetch ALL skins (batched, with disk JSON cache per version) ───────────
    public async Task<List<Skin>> FetchAllSkinsAsync(Action<int, int>? progress = null)
    {
        var cachePath = ConfigService.SkinDataPath(Version);
        if (File.Exists(cachePath))
        {
            try
            {
                var cached = await File.ReadAllTextAsync(cachePath);
                var list   = JsonSerializer.Deserialize<List<Skin>>(cached);
                // Accept cache only if it contains at least one skin with a real SkinLineId.
                // A cache where all SkinLineIds are 0 is stale (built before the skinLines fix).
                if (list?.Count > 0 && list.Any(s => s.SkinLineId > 0))
                {
                    progress?.Invoke(Champions.Count, Champions.Count);
                    return list;
                }
                // Stale cache — delete so it gets rebuilt with correct skin line data
                try { File.Delete(cachePath); } catch { }
            }
            catch { }
        }

        var result = new List<Skin>();
        int done   = 0;
        foreach (var batch in Champions.Chunk(12))
        {
            await Task.WhenAll(batch.Select(async champ =>
            {
                var skins = await FetchSkinsAsync(champ.Key);
                lock (result) result.AddRange(skins);
                int n = Interlocked.Increment(ref done);
                progress?.Invoke(n, Champions.Count);
            }));
        }

        try { await File.WriteAllTextAsync(cachePath, JsonSerializer.Serialize(result)); } catch { }
        return result;
    }

    // ── Skin lines (for COLECCIONES tab) ─────────────────────────────────────
    /// <summary>
    /// Builds skin line collections using CommunityDragon data, which reliably provides
    /// skinLines membership — unlike DDragon's per-champion JSON which omits the field
    /// on many patches. Result is disk-cached for 24 hours.
    ///
    /// Progress fires up to 4 times (one per network step), not 170 times.
    /// </summary>
    public async Task<List<SkinLine>> FetchSkinLinesAsync(Action<int, int>? progress = null)
    {
        // ── Disk cache (24 h) ──────────────────────────────────────────────
        var cachePath = Path.Combine(ConfigService.DataDir, "skinlines_result.json");
        if (File.Exists(cachePath) &&
            (DateTime.UtcNow - File.GetLastWriteTimeUtc(cachePath)).TotalHours < 24)
        {
            try
            {
                var cached = JsonSerializer.Deserialize<List<SkinLine>>(
                    await File.ReadAllTextAsync(cachePath));
                if (cached?.Count > 0)
                {
                    progress?.Invoke(4, 4);
                    return cached;
                }
            }
            catch { }
        }

        // ── Step 1: Champion integer IDs (DDragon champion.json) ──────────
        progress?.Invoke(0, 4);
        var champIds = new Dictionary<string, int>(); // champKey → int id
        try
        {
            var json = await _http.GetStringAsync(
                $"{Base}/cdn/{Version}/data/en_US/champion.json");
            using var doc = JsonDocument.Parse(json);
            foreach (var c in doc.RootElement.GetProperty("data").EnumerateObject())
                if (int.TryParse(c.Value.GetProperty("key").GetString(), out int id))
                    champIds[c.Name] = id;
        }
        catch { return new(); }

        var idToKey = champIds.ToDictionary(kv => kv.Value, kv => kv.Key);
        progress?.Invoke(1, 4);

        // ── Step 2: Skin line names (CDragon skinlines.json) ──────────────
        var nameMap = new Dictionary<int, string>();
        try
        {
            var cdJson = await _http.GetStringAsync(
                "https://raw.communitydragon.org/latest/plugins/rcp-be-lol-game-data/global/default/v1/skinlines.json");
            using var cdDoc = JsonDocument.Parse(cdJson);
            foreach (var el in cdDoc.RootElement.EnumerateArray())
                if (el.TryGetProperty("id",   out var idEl) &&
                    el.TryGetProperty("name", out var nameEl))
                    nameMap[idEl.GetInt32()] = nameEl.GetString() ?? "";
        }
        catch { }
        progress?.Invoke(2, 4);

        // ── Step 3: Skin → skin line membership (CDragon skins.json) ─────
        //    CDragon reliably includes the skinLines array; DDragon does not.
        var skinsBySkinLine = new Dictionary<int, List<Skin>>();
        try
        {
            using var longHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
            var skinsJson = await longHttp.GetStringAsync(
                "https://raw.communitydragon.org/latest/plugins/rcp-be-lol-game-data/global/default/v1/skins.json");
            using var skinsDoc = JsonDocument.Parse(skinsJson);

            var root = skinsDoc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in root.EnumerateObject())
                    if (int.TryParse(prop.Name, out int skinId))
                        AddSkinToLines(skinId, prop.Value, idToKey, nameMap, skinsBySkinLine);
            }
            else if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in root.EnumerateArray())
                    if (el.TryGetProperty("id", out var idEl))
                        AddSkinToLines(idEl.GetInt32(), el, idToKey, nameMap, skinsBySkinLine);
            }
        }
        catch { return new(); }
        progress?.Invoke(3, 4);

        // ── Build result ──────────────────────────────────────────────────
        var result = skinsBySkinLine
            .Select(kv => new SkinLine
            {
                Id    = kv.Key,
                Name  = nameMap.TryGetValue(kv.Key, out var n) && n.Length > 0 ? n : $"Línea {kv.Key}",
                // Deduplicate skins (a skin can appear in multiple skin lines in CDragon)
                Skins = kv.Value
                    .GroupBy(s => $"{s.ChampKey}_{s.Num}")
                    .Select(g => g.First())
                    .OrderBy(s => s.ChampKey)
                    .ToList()
            })
            .Where(sl => sl.Skins.Count >= 2)
            .OrderBy(sl => sl.Name)
            .ToList();

        // Persist cache
        try { await File.WriteAllTextAsync(cachePath, JsonSerializer.Serialize(result)); }
        catch { }

        progress?.Invoke(4, 4);
        return result;

        // ── Local helper ──────────────────────────────────────────────────
        static void AddSkinToLines(
            int skinId,
            JsonElement el,
            Dictionary<int, string> idToKey,
            Dictionary<int, string> nameMap,
            Dictionary<int, List<Skin>> skinsBySkinLine)
        {
            int champIntId = skinId / 1000;
            int num        = skinId % 1000;
            if (num == 0) return;
            if (!idToKey.TryGetValue(champIntId, out string? champKey)) return;

            var skinName = el.TryGetProperty("name", out var nameEl)
                ? nameEl.GetString() ?? "" : "";

            if (!el.TryGetProperty("skinLines", out var linesEl) ||
                linesEl.ValueKind != JsonValueKind.Array) return;

            foreach (var lineEl in linesEl.EnumerateArray())
            {
                if (!lineEl.TryGetProperty("id", out var lineIdEl)) continue;
                int lineId = lineIdEl.GetInt32();
                if (lineId == 0) continue;

                if (!skinsBySkinLine.TryGetValue(lineId, out var list))
                    skinsBySkinLine[lineId] = list = new();

                list.Add(new Skin
                {
                    ChampKey     = champKey,
                    Num          = num,
                    Name         = skinName,
                    SkinLineId   = lineId,
                    SkinLineName = nameMap.TryGetValue(lineId, out var ln) ? ln : "",
                });
            }
        }
    }

    // ── Newest skins (for NOVEDADES tab) ─────────────────────────────────────
    /// <summary>
    /// Returns the newest skins: genuinely new ones (not in the previous snapshot) appear
    /// first; remaining slots are filled with the most recently numbered skins so the tab
    /// always shows at least <paramref name="count"/> skins regardless of patch size.
    /// </summary>
    public async Task<List<Skin>> GetNewestSkinsAsync(int count = 20)
    {
        var prevPath = ConfigService.PreviousSkinDataPath();
        var current  = await FetchAllSkinsAsync();

        // Skins sorted newest-first by skin num (higher num = more recently added in DDragon)
        var recent = current.Where(s => s.Num > 0).OrderByDescending(s => s.Num).ToList();

        if (File.Exists(prevPath))
        {
            try
            {
                var prevJson = await File.ReadAllTextAsync(prevPath);
                var prev     = JsonSerializer.Deserialize<List<Skin>>(prevJson);
                if (prev != null)
                {
                    var prevIds  = prev.Select(s => $"{s.ChampKey}_{s.Num}").ToHashSet();
                    var newSkins = recent.Where(s => !prevIds.Contains($"{s.ChampKey}_{s.Num}")).ToList();

                    if (newSkins.Count > 0)
                    {
                        // New skins up front; fill the rest with latest-numbered (no duplicates)
                        var newIds     = newSkins.Select(s => $"{s.ChampKey}_{s.Num}").ToHashSet();
                        var supplement = recent.Where(s => !newIds.Contains($"{s.ChampKey}_{s.Num}"))
                                               .Take(count - newSkins.Count);
                        return newSkins.Concat(supplement).Take(count).ToList();
                    }
                }
            }
            catch { }
        }
        else
        {
            // First run — save current as baseline so next patch shows genuinely new skins
            try { await File.WriteAllTextAsync(prevPath, JsonSerializer.Serialize(current)); } catch { }
        }

        return recent.Take(count).ToList();
    }

    // ── Background version watcher ────────────────────────────────────────────
    public void StartVersionWatcher()
    {
        _versionTimer = new System.Threading.Timer(async _ =>
        {
            try
            {
                var verJson = await _http.GetStringAsync($"{Base}/api/versions.json");
                var vers    = JsonSerializer.Deserialize<string[]>(verJson);
                if (vers?.Length > 0 && vers[0] != Version)
                {
                    var oldPath = ConfigService.SkinDataPath(Version);
                    if (File.Exists(oldPath))
                        try { File.Copy(oldPath, ConfigService.PreviousSkinDataPath(), overwrite: true); } catch { }
                    Version = vers[0];
                    VersionUpdated?.Invoke(Version);
                }
            }
            catch { }
        }, null, TimeSpan.FromHours(1), TimeSpan.FromHours(6));
    }

    public static string SplashUrl(string key, int num) =>
        $"{Base}/cdn/img/champion/splash/{key}_{num}.jpg";

    // ── Pre-download splash arts to local cache (background task) ─────────────
    // Processes in batches of 6 concurrent downloads.
    // Skips files already cached and large enough to be a real image.
    public async Task PreloadSplashArtsAsync(
        List<(string key, int num)> targets,
        Action<int, int>? progress = null)
    {
        Directory.CreateDirectory(ConfigService.SplashDir);
        int done  = 0;
        int total = targets.Count;

        foreach (var batch in targets.Chunk(6))
        {
            await Task.WhenAll(batch.Select(async t =>
            {
                var path = ConfigService.SplashPath(t.key, t.num);
                if (!File.Exists(path) || new FileInfo(path).Length < 10_000)
                {
                    try
                    {
                        var bytes = await _http.GetByteArrayAsync(SplashUrl(t.key, t.num));
                        if (bytes.Length > 10_000)
                            await File.WriteAllBytesAsync(path, bytes);
                    }
                    catch { }
                }
                progress?.Invoke(Interlocked.Increment(ref done), total);
            }));
        }
    }

    public void Dispose() => _versionTimer?.Dispose();

    // ── Animated splash map ───────────────────────────────────────────────────
    /// <summary>
    /// Builds a lookup of "ChampKey_num" → CommunityDragon video URL for skins that have
    /// animated splash art (.webm). Uses CDragon's files.exported.txt flat file listing
    /// (much more complete than skins.json splashVideoPath, which only lists recent skins).
    /// Result is disk-cached for 24 hours so subsequent opens are instant.
    /// Cache is named _v2 to force regeneration from the old skins.json-based format.
    /// </summary>
    public static async Task<Dictionary<string, string>> FetchAnimatedSplashMapAsync()
    {
        var cachePath = Path.Combine(ConfigService.DataDir, "animated_map_v2.json");

        if (File.Exists(cachePath) &&
            (DateTime.UtcNow - File.GetLastWriteTimeUtc(cachePath)).TotalHours < 24)
        {
            try
            {
                var cached = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    await File.ReadAllTextAsync(cachePath));
                if (cached is { Count: > 0 }) return cached;
            }
            catch { }
        }

        var result = new Dictionary<string, string>();
        try
        {
            // 1. Build lowercase champion name → DDragon key map
            //    Start from fallback list, enrich with live DDragon champion.json
            var lowerToKey = GetFallbackChampions()
                .ToDictionary(c => c.Key.ToLowerInvariant(), c => c.Key);
            try
            {
                string version = "latest";
                try
                {
                    var verJson = await _http.GetStringAsync($"{Base}/api/versions.json");
                    var vers    = JsonSerializer.Deserialize<string[]>(verJson);
                    if (vers?.Length > 0) version = vers[0];
                }
                catch { }

                var json = await _http.GetStringAsync(
                    $"{Base}/cdn/{version}/data/en_US/champion.json");
                using var doc = JsonDocument.Parse(json);
                foreach (var c in doc.RootElement.GetProperty("data").EnumerateObject())
                    lowerToKey[c.Name.ToLowerInvariant()] = c.Name;
            }
            catch { }

            // 2. Fetch CDragon file listing and scan for animated splash webm files.
            //    files.exported.txt is a flat text list of all CDragon assets — much faster
            //    than parsing the multi-MB skins.json, and covers all animated splash files
            //    including legacy Ultimate skins not listed in splashVideoPath.
            using var http2 = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            var fileList = await http2.GetStringAsync(
                "https://raw.communitydragon.org/latest/cdragon/files.exported.txt");

            const string CdnBase    = "https://raw.communitydragon.org/latest/";
            const string CharToken  = "assets/characters/";
            const string SkinsToken = "/skins/skin";
            const string AnimToken  = "/animatedsplash/";
            const string Suffix     = "_centered.webm";

            foreach (var line in fileList.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!line.Contains(AnimToken,  StringComparison.OrdinalIgnoreCase)) continue;
                if (!line.EndsWith(Suffix,     StringComparison.OrdinalIgnoreCase)) continue;

                // Extract champion name: ...assets/characters/{champ}/skins/...
                int charIdx = line.IndexOf(CharToken, StringComparison.OrdinalIgnoreCase);
                if (charIdx < 0) continue;
                int champStart = charIdx + CharToken.Length;
                int skinsIdx   = line.IndexOf(SkinsToken, champStart, StringComparison.OrdinalIgnoreCase);
                if (skinsIdx < 0) continue;
                var champLower = line[champStart..skinsIdx];

                // Extract skin number: .../skin{num}/animatedsplash/...
                int numStart = skinsIdx + SkinsToken.Length;
                int numEnd   = line.IndexOf('/', numStart);
                if (numEnd < 0) continue;
                if (!int.TryParse(line[numStart..numEnd], out int skinNum)) continue;

                if (!lowerToKey.TryGetValue(champLower, out string? champKey)) continue;

                result[$"{champKey}_{skinNum}"] = CdnBase + line.TrimStart('/');
            }

            // Persist cache
            try { await File.WriteAllTextAsync(cachePath, JsonSerializer.Serialize(result)); }
            catch { }
        }
        catch { }

        return result;

    }

    // ── Fallback champion list ────────────────────────────────────────────────
    public static List<Champion> GetFallbackChampions() =>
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
