using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// ══════════════════════════════════════════════════════════════
//  ENTRY POINT
// ══════════════════════════════════════════════════════════════
class Program {
    [STAThread]
    static void Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        SetIE11Mode();

        string mode = args.Length > 0 ? args[0].ToLower().Replace("/","").Replace("-","") : "";

        if (mode == "s") {
            foreach (Screen s in Screen.AllScreens)
                new ScreensaverForm(s.Bounds, true, IntPtr.Zero).Show();
            Application.Run();
        } else if (mode.StartsWith("p") && args.Length > 1) {
            IntPtr hwnd = new IntPtr(long.Parse(args[1]));
            Application.Run(new ScreensaverForm(Rectangle.Empty, false, hwnd));
        } else {
            Application.Run(new MainForm());
        }
    }

    static void SetIE11Mode() {
        try {
            string exe = Path.GetFileName(Application.ExecutablePath);
            Registry.SetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Internet Explorer\Main\FeatureControl\FEATURE_BROWSER_EMULATION",
                exe, 11001, RegistryValueKind.DWord);
        } catch {}
    }
}

// ══════════════════════════════════════════════════════════════
//  CHAMPION DATA
// ══════════════════════════════════════════════════════════════
class Champ { public string K, N; }

static class ChampionList {
    public static readonly Champ[] All = {
        new Champ{K="Aatrox",N="Aatrox"},new Champ{K="Ahri",N="Ahri"},new Champ{K="Akali",N="Akali"},
        new Champ{K="Akshan",N="Akshan"},new Champ{K="Alistar",N="Alistar"},new Champ{K="Ambessa",N="Ambessa"},
        new Champ{K="Amumu",N="Amumu"},new Champ{K="Anivia",N="Anivia"},new Champ{K="Annie",N="Annie"},
        new Champ{K="Aphelios",N="Aphelios"},new Champ{K="Ashe",N="Ashe"},new Champ{K="AurelionSol",N="Aurelion Sol"},
        new Champ{K="Aurora",N="Aurora"},new Champ{K="Azir",N="Azir"},new Champ{K="Bard",N="Bard"},
        new Champ{K="Belveth",N="Bel'Veth"},new Champ{K="Blitzcrank",N="Blitzcrank"},new Champ{K="Brand",N="Brand"},
        new Champ{K="Braum",N="Braum"},new Champ{K="Briar",N="Briar"},new Champ{K="Caitlyn",N="Caitlyn"},
        new Champ{K="Camille",N="Camille"},new Champ{K="Cassiopeia",N="Cassiopeia"},new Champ{K="Chogath",N="Cho'Gath"},
        new Champ{K="Corki",N="Corki"},new Champ{K="Darius",N="Darius"},new Champ{K="Diana",N="Diana"},
        new Champ{K="Draven",N="Draven"},new Champ{K="DrMundo",N="Dr. Mundo"},new Champ{K="Ekko",N="Ekko"},
        new Champ{K="Elise",N="Elise"},new Champ{K="Evelynn",N="Evelynn"},new Champ{K="Ezreal",N="Ezreal"},
        new Champ{K="Fiddlesticks",N="Fiddlesticks"},new Champ{K="Fiora",N="Fiora"},new Champ{K="Fizz",N="Fizz"},
        new Champ{K="Galio",N="Galio"},new Champ{K="Gangplank",N="Gangplank"},new Champ{K="Garen",N="Garen"},
        new Champ{K="Gnar",N="Gnar"},new Champ{K="Gragas",N="Gragas"},new Champ{K="Graves",N="Graves"},
        new Champ{K="Gwen",N="Gwen"},new Champ{K="Hecarim",N="Hecarim"},new Champ{K="Heimerdinger",N="Heimerdinger"},
        new Champ{K="Hwei",N="Hwei"},new Champ{K="Illaoi",N="Illaoi"},new Champ{K="Irelia",N="Irelia"},
        new Champ{K="Ivern",N="Ivern"},new Champ{K="Janna",N="Janna"},new Champ{K="JarvanIV",N="Jarvan IV"},
        new Champ{K="Jax",N="Jax"},new Champ{K="Jayce",N="Jayce"},new Champ{K="Jhin",N="Jhin"},
        new Champ{K="Jinx",N="Jinx"},new Champ{K="KSante",N="K'Sante"},new Champ{K="Kaisa",N="Kai'Sa"},
        new Champ{K="Kalista",N="Kalista"},new Champ{K="Karma",N="Karma"},new Champ{K="Karthus",N="Karthus"},
        new Champ{K="Kassadin",N="Kassadin"},new Champ{K="Katarina",N="Katarina"},new Champ{K="Kayle",N="Kayle"},
        new Champ{K="Kayn",N="Kayn"},new Champ{K="Kennen",N="Kennen"},new Champ{K="Khazix",N="Kha'Zix"},
        new Champ{K="Kindred",N="Kindred"},new Champ{K="Kled",N="Kled"},new Champ{K="KogMaw",N="Kog'Maw"},
        new Champ{K="Leblanc",N="LeBlanc"},new Champ{K="LeeSin",N="Lee Sin"},new Champ{K="Leona",N="Leona"},
        new Champ{K="Lillia",N="Lillia"},new Champ{K="Lissandra",N="Lissandra"},new Champ{K="Lucian",N="Lucian"},
        new Champ{K="Lulu",N="Lulu"},new Champ{K="Lux",N="Lux"},new Champ{K="Malphite",N="Malphite"},
        new Champ{K="Malzahar",N="Malzahar"},new Champ{K="Maokai",N="Maokai"},new Champ{K="MasterYi",N="Master Yi"},
        new Champ{K="Mel",N="Mel"},new Champ{K="Milio",N="Milio"},new Champ{K="MissFortune",N="Miss Fortune"},
        new Champ{K="MonkeyKing",N="Wukong"},new Champ{K="Mordekaiser",N="Mordekaiser"},new Champ{K="Morgana",N="Morgana"},
        new Champ{K="Naafiri",N="Naafiri"},new Champ{K="Nami",N="Nami"},new Champ{K="Nasus",N="Nasus"},
        new Champ{K="Nautilus",N="Nautilus"},new Champ{K="Neeko",N="Neeko"},new Champ{K="Nidalee",N="Nidalee"},
        new Champ{K="Nilah",N="Nilah"},new Champ{K="Nocturne",N="Nocturne"},new Champ{K="Nunu",N="Nunu"},
        new Champ{K="Olaf",N="Olaf"},new Champ{K="Orianna",N="Orianna"},new Champ{K="Ornn",N="Ornn"},
        new Champ{K="Pantheon",N="Pantheon"},new Champ{K="Poppy",N="Poppy"},new Champ{K="Pyke",N="Pyke"},
        new Champ{K="Qiyana",N="Qiyana"},new Champ{K="Quinn",N="Quinn"},new Champ{K="Rakan",N="Rakan"},
        new Champ{K="Rammus",N="Rammus"},new Champ{K="RekSai",N="Rek'Sai"},new Champ{K="Rell",N="Rell"},
        new Champ{K="Renata",N="Renata Glasc"},new Champ{K="Renekton",N="Renekton"},new Champ{K="Rengar",N="Rengar"},
        new Champ{K="Riven",N="Riven"},new Champ{K="Rumble",N="Rumble"},new Champ{K="Ryze",N="Ryze"},
        new Champ{K="Samira",N="Samira"},new Champ{K="Sejuani",N="Sejuani"},new Champ{K="Senna",N="Senna"},
        new Champ{K="Seraphine",N="Seraphine"},new Champ{K="Sett",N="Sett"},new Champ{K="Shaco",N="Shaco"},
        new Champ{K="Shen",N="Shen"},new Champ{K="Shyvana",N="Shyvana"},new Champ{K="Singed",N="Singed"},
        new Champ{K="Sion",N="Sion"},new Champ{K="Sivir",N="Sivir"},new Champ{K="Skarner",N="Skarner"},
        new Champ{K="Smolder",N="Smolder"},new Champ{K="Sona",N="Sona"},new Champ{K="Soraka",N="Soraka"},
        new Champ{K="Swain",N="Swain"},new Champ{K="Sylas",N="Sylas"},new Champ{K="Syndra",N="Syndra"},
        new Champ{K="TahmKench",N="Tahm Kench"},new Champ{K="Taliyah",N="Taliyah"},new Champ{K="Talon",N="Talon"},
        new Champ{K="Taric",N="Taric"},new Champ{K="Teemo",N="Teemo"},new Champ{K="Thresh",N="Thresh"},
        new Champ{K="Tristana",N="Tristana"},new Champ{K="Trundle",N="Trundle"},new Champ{K="Tryndamere",N="Tryndamere"},
        new Champ{K="TwistedFate",N="Twisted Fate"},new Champ{K="Twitch",N="Twitch"},new Champ{K="Udyr",N="Udyr"},
        new Champ{K="Urgot",N="Urgot"},new Champ{K="Varus",N="Varus"},new Champ{K="Vayne",N="Vayne"},
        new Champ{K="Veigar",N="Veigar"},new Champ{K="Velkoz",N="Vel'Koz"},new Champ{K="Vex",N="Vex"},
        new Champ{K="Vi",N="Vi"},new Champ{K="Viego",N="Viego"},new Champ{K="Viktor",N="Viktor"},
        new Champ{K="Vladimir",N="Vladimir"},new Champ{K="Volibear",N="Volibear"},new Champ{K="Warwick",N="Warwick"},
        new Champ{K="Xayah",N="Xayah"},new Champ{K="Xerath",N="Xerath"},new Champ{K="XinZhao",N="Xin Zhao"},
        new Champ{K="Yasuo",N="Yasuo"},new Champ{K="Yone",N="Yone"},new Champ{K="Yorick",N="Yorick"},
        new Champ{K="Yuumi",N="Yuumi"},new Champ{K="Zac",N="Zac"},new Champ{K="Zed",N="Zed"},
        new Champ{K="Zeri",N="Zeri"},new Champ{K="Ziggs",N="Ziggs"},new Champ{K="Zilean",N="Zilean"},
        new Champ{K="Zoe",N="Zoe"},new Champ{K="Zyra",N="Zyra"}
    };
}

// ══════════════════════════════════════════════════════════════
//  CONFIG
// ══════════════════════════════════════════════════════════════
class AppConfig {
    public HashSet<string> Selected = new HashSet<string>();
    public bool AllSkins       = true;
    public int  SlideSeconds   = 10;
    public bool WallpaperOn    = false;
    public int  WallpaperMins  = 30;

    static string Dir  { get { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"LeagueDisplaysNew"); Directory.CreateDirectory(d); return d; } }
    public static string CfgPath { get { return Path.Combine(Dir, "config.txt"); } }
    public static string WpPath  { get { return Path.Combine(Dir, "wallpaper.jpg"); } }

    public static AppConfig Load() {
        var c = new AppConfig();
        if (!File.Exists(CfgPath)) { foreach (var ch in ChampionList.All) c.Selected.Add(ch.K); return c; }
        try {
            foreach (var ln in File.ReadAllLines(CfgPath)) {
                var p = ln.Split(new[]{'='},2); if (p.Length != 2) continue;
                switch (p[0]) {
                    case "sel":   foreach (var k in p[1].Split(',')) if (k.Length>0) c.Selected.Add(k); break;
                    case "skins": c.AllSkins      = p[1]=="1"; break;
                    case "dur":   int.TryParse(p[1], out c.SlideSeconds); break;
                    case "wp":    c.WallpaperOn   = p[1]=="1"; break;
                    case "wpm":   int.TryParse(p[1], out c.WallpaperMins); break;
                }
            }
        } catch {}
        return c;
    }

    public void Save() {
        File.WriteAllLines(CfgPath, new[]{
            "sel="   + string.Join(",", Selected),
            "skins=" + (AllSkins?"1":"0"),
            "dur="   + SlideSeconds,
            "wp="    + (WallpaperOn?"1":"0"),
            "wpm="   + WallpaperMins
        });
    }

    public string SelectedKeysJs() {
        var keys = new List<string>(Selected);
        var sb = new System.Text.StringBuilder("[");
        for (int i=0; i<keys.Count; i++) { if (i>0) sb.Append(","); sb.Append("\"").Append(keys[i]).Append("\""); }
        sb.Append("]");
        return sb.ToString();
    }
}

// ══════════════════════════════════════════════════════════════
//  WALLPAPER SERVICE  (system tray + rotation timer)
// ══════════════════════════════════════════════════════════════
class WallpaperService : IDisposable {
    [DllImport("user32.dll",CharSet=CharSet.Auto)]
    static extern int SystemParametersInfo(int a, int b, string c, int d);
    const int SPI_SETDESKWALLPAPER = 0x0014;
    const int SPIF = 0x03;

    NotifyIcon tray;
    System.Windows.Forms.Timer timer;
    AppConfig cfg;
    Random rng = new Random();

    public WallpaperService(AppConfig config) {
        cfg = config;

        tray = new NotifyIcon {
            Text    = "League Displays",
            Icon    = SystemIcons.Application,
            Visible = true
        };
        var menu = new ContextMenu(new MenuItem[]{
            new MenuItem("Siguiente fondo", (s,e) => ChangeWallpaperAsync()),
            new MenuItem("Abrir configurador", (s,e) => OpenConfigurator()),
            new MenuItem("-"),
            new MenuItem("Salir", (s,e) => { Dispose(); Application.Exit(); })
        });
        tray.ContextMenu = menu;
        tray.DoubleClick += (s,e) => OpenConfigurator();

        timer = new System.Windows.Forms.Timer { Interval = cfg.WallpaperMins * 60 * 1000 };
        timer.Tick += (s,e) => ChangeWallpaperAsync();
        timer.Start();

        ChangeWallpaperAsync();
    }

    void OpenConfigurator() {
        var f = Application.OpenForms["MainForm"] as MainForm;
        if (f != null) { f.Show(); f.BringToFront(); }
        else { new MainForm().Show(); }
    }

    public void UpdateConfig(AppConfig c) {
        cfg = c;
        timer.Interval = Math.Max(1, c.WallpaperMins) * 60 * 1000;
    }

    public void ChangeWallpaperAsync() {
        var keys = new List<string>(cfg.Selected);
        if (keys.Count == 0) return;
        string key = keys[rng.Next(keys.Count)];
        string url = "https://ddragon.leagueoflegends.com/cdn/img/champion/splash/" + key + "_0.jpg";
        var wc = new WebClient();
        wc.DownloadFileCompleted += (s,e) => {
            if (e.Error == null) {
                try { SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, AppConfig.WpPath, SPIF); }
                catch {}
            }
        };
        try { wc.DownloadFileAsync(new Uri(url), AppConfig.WpPath); } catch {}
    }

    public void ShowTrayHint() {
        tray.ShowBalloonTip(3000, "League Displays", "Sigue corriendo en segundo plano. Doble clic para abrir.", ToolTipIcon.Info);
    }

    public void Dispose() {
        if (timer != null) { timer.Stop(); timer.Dispose(); timer = null; }
        if (tray  != null) { tray.Visible = false; tray.Dispose(); tray = null; }
    }
}

// ══════════════════════════════════════════════════════════════
//  MAIN FORM  (Configurador)
// ══════════════════════════════════════════════════════════════
class MainForm : Form {
    static readonly Color BG    = Color.FromArgb(5, 10, 18);
    static readonly Color PANEL = Color.FromArgb(12, 20, 32);
    static readonly Color GOLD  = Color.FromArgb(200, 170, 110);
    static readonly Color DIM   = Color.FromArgb(100, 85, 55);
    static readonly Color HOVER = Color.FromArgb(30, 40, 55);
    static Font FontMain  = new Font("Segoe UI", 10f);
    static Font FontTitle = new Font("Segoe UI", 12f, FontStyle.Bold);
    static Font FontSmall = new Font("Segoe UI", 9f);

    CheckedListBox champList;
    CheckBox chkAllSkins, chkWallpaper;
    ComboBox cbDuration, cbInterval;
    Label lblStatus;
    AppConfig cfg;
    WallpaperService wpSvc;

    public MainForm() {
        cfg = AppConfig.Load();
        Name = "MainForm";
        Text = "League Displays";
        Size = new Size(800, 620);
        MinimumSize = new Size(700, 500);
        BackColor = BG;
        ForeColor = GOLD;
        Font = FontMain;
        StartPosition = FormStartPosition.CenterScreen;

        // Keep running in tray if wallpaper is on
        FormClosing += OnClosing;

        BuildUI();
        if (cfg.WallpaperOn) StartWallpaperService();
    }

    void BuildUI() {
        // ── Header ──────────────────────────────────────────────
        var header = new Panel { Dock=DockStyle.Top, Height=60, BackColor=Color.FromArgb(8,14,24), Padding=new Padding(20,0,20,0) };
        var lbTitle = new Label { Text="LEAGUE DISPLAYS", Font=new Font("Segoe UI",16f,FontStyle.Bold), ForeColor=GOLD, AutoSize=true, Top=18, Left=20 };
        var lbSub   = new Label { Text="Configurador", Font=FontSmall, ForeColor=DIM, AutoSize=true, Top=42, Left=22 };
        header.Controls.AddRange(new Control[]{lbTitle,lbSub});

        // ── Left: Champion list ──────────────────────────────────
        var leftPanel = new Panel { Dock=DockStyle.Left, Width=340, BackColor=PANEL, Padding=new Padding(12) };

        var searchBox = new TextBox { Text="", Dock=DockStyle.Top, BackColor=Color.FromArgb(18,28,42), ForeColor=GOLD, BorderStyle=BorderStyle.FixedSingle, Font=FontMain, Height=32 };
        // Manual placeholder
        searchBox.ForeColor = DIM;
        searchBox.Text = "Buscar campeón...";
        searchBox.GotFocus  += (s,e) => { if(searchBox.Text=="Buscar campeón..."){searchBox.Text="";searchBox.ForeColor=GOLD;} };
        searchBox.LostFocus += (s,e) => { if(searchBox.Text==""){searchBox.Text="Buscar campeón...";searchBox.ForeColor=DIM;} };
        searchBox.TextChanged += (s,e) => FilterChamps(searchBox.Text);

        var btnRow = new FlowLayoutPanel { Dock=DockStyle.Top, Height=34, BackColor=PANEL, FlowDirection=FlowDirection.LeftToRight };
        btnRow.Controls.Add(MakeBtn("Todos", () => SetAll(true)));
        btnRow.Controls.Add(MakeBtn("Ninguno", () => SetAll(false)));

        champList = new CheckedListBox {
            Dock=DockStyle.Fill, BackColor=Color.FromArgb(8,15,25),
            ForeColor=GOLD, BorderStyle=BorderStyle.None, Font=FontMain,
            CheckOnClick=true, IntegralHeight=false
        };
        foreach (var c in ChampionList.All) {
            int i = champList.Items.Add(c.N);
            champList.SetItemChecked(i, cfg.Selected.Contains(c.K));
        }
        var lbCount = new Label { Dock=DockStyle.Bottom, Height=22, ForeColor=DIM, Font=FontSmall, TextAlign=ContentAlignment.MiddleLeft };
        champList.ItemCheck += (s,e) => {
            int n = champList.CheckedItems.Count + (e.NewValue==CheckState.Checked?1:-1);
            lbCount.Text = "  " + n + " campeones seleccionados";
        };
        lbCount.Text = "  " + champList.CheckedItems.Count + " campeones seleccionados";

        leftPanel.Controls.Add(champList);
        leftPanel.Controls.Add(lbCount);
        leftPanel.Controls.Add(btnRow);
        leftPanel.Controls.Add(searchBox);
        leftPanel.Controls.Add(new Label { Text="CAMPEONES", Font=new Font("Segoe UI",8f,FontStyle.Bold), ForeColor=DIM, Dock=DockStyle.Top, Height=24, TextAlign=ContentAlignment.BottomLeft });

        // ── Right: Settings ──────────────────────────────────────
        var rightPanel = new Panel { Dock=DockStyle.Fill, BackColor=BG, Padding=new Padding(24,16,24,16) };

        // Screensaver section
        var lbScr = MakeSection("PROTECTOR DE PANTALLA");
        chkAllSkins = new CheckBox { Text="Incluir todos los skins de cada campeón", ForeColor=GOLD, AutoSize=true, Checked=cfg.AllSkins, BackColor=Color.Transparent, Top=lbScr.Bottom+10, Left=0 };

        var lbDur  = new Label { Text="Tiempo por imagen:", ForeColor=DIM, AutoSize=true, Top=chkAllSkins.Bottom+14, Left=0, Font=FontSmall };
        cbDuration = new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList, Width=140, Top=lbDur.Bottom+4, Left=0, BackColor=Color.FromArgb(18,28,42), ForeColor=GOLD, FlatStyle=FlatStyle.Flat };
        cbDuration.Items.AddRange(new object[]{"5 segundos","10 segundos","15 segundos","20 segundos","30 segundos"});
        int di = new[]{5,10,15,20,30}.IndexOf(cfg.SlideSeconds); cbDuration.SelectedIndex = di<0?1:di;

        var btnScr = MakeBigBtn("▶  Probar protector de pantalla", () => {
            SaveConfig();
            new ScreensaverForm(Screen.PrimaryScreen.Bounds, true, IntPtr.Zero).ShowDialog();
        });
        btnScr.Top = cbDuration.Bottom + 18;

        // Divider
        var div = new Panel { Height=1, Left=0, Top=btnScr.Bottom+20, BackColor=Color.FromArgb(30,40,55) };

        // Wallpaper section
        var lbWp = MakeSection("FONDO DE ESCRITORIO");
        lbWp.Top = div.Bottom + 16;

        chkWallpaper = new CheckBox { Text="Activar rotación automática de fondo", ForeColor=GOLD, AutoSize=true, Checked=cfg.WallpaperOn, BackColor=Color.Transparent, Top=lbWp.Bottom+10, Left=0 };

        var lbInt = new Label { Text="Cambiar fondo cada:", ForeColor=DIM, AutoSize=true, Top=chkWallpaper.Bottom+14, Left=0, Font=FontSmall };
        cbInterval = new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList, Width=160, Top=lbInt.Bottom+4, Left=0, BackColor=Color.FromArgb(18,28,42), ForeColor=GOLD, FlatStyle=FlatStyle.Flat };
        cbInterval.Items.AddRange(new object[]{"5 minutos","15 minutos","30 minutos","1 hora","2 horas","4 horas"});
        int[] mins = {5,15,30,60,120,240};
        int wi = Array.IndexOf(mins, cfg.WallpaperMins); cbInterval.SelectedIndex = wi<0?2:wi;

        var btnWpNow = MakeBigBtn("🖼  Cambiar fondo ahora", () => {
            SaveConfig();
            if (wpSvc == null && cfg.WallpaperOn) StartWallpaperService();
            else if (wpSvc != null) wpSvc.ChangeWallpaperAsync();
            else { var tmp = new AppConfig{Selected=cfg.Selected}; new WallpaperService(tmp).ChangeWallpaperAsync(); }
        });
        btnWpNow.Top = cbInterval.Bottom + 18;

        // Save button
        lblStatus = new Label { ForeColor=DIM, AutoSize=true, Font=FontSmall };
        var btnSave = MakeBigBtn("💾  Guardar configuración", SaveAndApply);

        // Layout everything in rightPanel using anchor
        int[] tops = { 0 };
        Action<Control> add = c => { c.Left=0; rightPanel.Controls.Add(c); };

        // Set anchor for resizing
        foreach (Control c in new Control[]{lbScr,chkAllSkins,lbDur,cbDuration,btnScr,div,lbWp,chkWallpaper,lbInt,cbInterval,btnWpNow}) {
            c.Anchor = AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
            rightPanel.Controls.Add(c);
        }
        div.Width = rightPanel.ClientSize.Width - 48;

        // Reposition save at bottom
        btnSave.Dock = DockStyle.Bottom;
        lblStatus.Dock = DockStyle.Bottom;
        rightPanel.Controls.Add(lblStatus);
        rightPanel.Controls.Add(btnSave);

        // ── Assemble ─────────────────────────────────────────────
        var splitter = new Splitter { Dock=DockStyle.Left, Width=1, BackColor=Color.FromArgb(30,40,55) };
        Controls.Add(rightPanel);
        Controls.Add(splitter);
        Controls.Add(leftPanel);
        Controls.Add(header);
    }

    Label MakeSection(string txt) {
        return new Label { Text=txt, Font=new Font("Segoe UI",8f,FontStyle.Bold), ForeColor=DIM, AutoSize=true, Left=0, Top=0 };
    }

    Button MakeBtn(string txt, Action a) {
        var b = new Button { Text=txt, FlatStyle=FlatStyle.Flat, BackColor=PANEL, ForeColor=GOLD, Font=FontSmall, AutoSize=true, Margin=new Padding(0,2,6,2) };
        b.FlatAppearance.BorderColor = Color.FromArgb(40,55,75);
        b.Click += (s,e) => a();
        return b;
    }

    Button MakeBigBtn(string txt, Action a) {
        var b = new Button { Text=txt, FlatStyle=FlatStyle.Flat, BackColor=Color.FromArgb(25,35,50), ForeColor=GOLD, Font=FontMain, Height=40, Left=0, Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right };
        b.FlatAppearance.BorderColor = GOLD;
        b.Click += (s,e) => a();
        return b;
    }

    void FilterChamps(string q) {
        champList.Items.Clear();
        q = q.ToLower();
        foreach (var c in ChampionList.All) {
            if (q.Length == 0 || c.N.ToLower().Contains(q) || c.K.ToLower().Contains(q)) {
                int i = champList.Items.Add(c.N);
                champList.SetItemChecked(i, cfg.Selected.Contains(c.K));
            }
        }
    }

    void SetAll(bool v) {
        for (int i=0; i<champList.Items.Count; i++) champList.SetItemChecked(i, v);
    }

    void ReadUIToConfig() {
        cfg.Selected.Clear();
        for (int i=0; i<champList.Items.Count; i++) {
            if (!champList.GetItemChecked(i)) continue;
            string name = champList.Items[i].ToString();
            var ch = Array.Find(ChampionList.All, x => x.N == name);
            if (ch != null) cfg.Selected.Add(ch.K);
        }
        cfg.AllSkins = chkAllSkins.Checked;
        int[] durs = {5,10,15,20,30};
        cfg.SlideSeconds = cbDuration.SelectedIndex>=0 ? durs[cbDuration.SelectedIndex] : 10;
        cfg.WallpaperOn  = chkWallpaper.Checked;
        int[] mns = {5,15,30,60,120,240};
        cfg.WallpaperMins = cbInterval.SelectedIndex>=0 ? mns[cbInterval.SelectedIndex] : 30;
    }

    void SaveConfig() { ReadUIToConfig(); cfg.Save(); }

    void SaveAndApply() {
        SaveConfig();
        lblStatus.Text = "  ✓ Guardado — " + cfg.Selected.Count + " campeones activos";

        if (cfg.WallpaperOn) {
            if (wpSvc == null) StartWallpaperService();
            else wpSvc.UpdateConfig(cfg);
        } else {
            if (wpSvc != null) { wpSvc.Dispose(); wpSvc = null; }
        }
    }

    void StartWallpaperService() {
        if (wpSvc != null) { wpSvc.Dispose(); wpSvc = null; }
        wpSvc = new WallpaperService(cfg);
    }

    void OnClosing(object s, FormClosingEventArgs e) {
        if (e.CloseReason == CloseReason.UserClosing && wpSvc != null) {
            e.Cancel = true;
            Hide();
            wpSvc.ShowTrayHint();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
        if (wpSvc != null) wpSvc.Dispose();
        base.OnFormClosed(e);
    }
}

// ══════════════════════════════════════════════════════════════
//  SCREENSAVER FORM
// ══════════════════════════════════════════════════════════════
class ScreensaverForm : Form {
    [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr c, IntPtr p);
    [DllImport("user32.dll")] static extern bool   GetClientRect(IntPtr h, out RECT r);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L,T,R,B; }

    WebBrowser wb;
    Point lastMouse = Point.Empty;
    bool firstMove  = true;
    string tempHtml;
    InputFilter filter;

    public ScreensaverForm(Rectangle bounds, bool full, IntPtr previewHwnd) {
        BackColor = Color.Black;
        Text      = "League Displays";

        if (previewHwnd != IntPtr.Zero) {
            FormBorderStyle = FormBorderStyle.None;
            RECT r; GetClientRect(previewHwnd, out r);
            Size = new Size(r.R, r.B); Location = new Point(0, 0);
            SetParent(Handle, previewHwnd);
        } else if (full) {
            FormBorderStyle = FormBorderStyle.None;
            Bounds = bounds; TopMost = true; Cursor.Hide();
        }

        wb = new WebBrowser {
            Dock = DockStyle.Fill, ScrollBarsEnabled = false,
            ScriptErrorsSuppressed = true,
            IsWebBrowserContextMenuEnabled = false,
            WebBrowserShortcutsEnabled = false
        };
        Controls.Add(wb);

        var cfg = AppConfig.Load();
        tempHtml = Path.Combine(Path.GetTempPath(), "leaguedisplays_scr.html");
        File.WriteAllText(tempHtml, ScreensaverHtml.Get(cfg.SelectedKeysJs(), cfg.SlideSeconds, cfg.AllSkins), System.Text.Encoding.UTF8);
        wb.Navigate(new Uri(tempHtml));

        if (full) {
            // Global message filter — intercepts input before WebBrowser consumes it
            filter = new InputFilter(this);
            Application.AddMessageFilter(filter);
        }
    }

    public void TryClose() {
        if (InvokeRequired) { Invoke(new Action(() => TryClose())); return; }
        Cursor.Show();
        if (filter != null) Application.RemoveMessageFilter(filter);
        Close();
    }

    public void OnMouseMoved(Point p) {
        if (firstMove) { lastMouse = p; firstMove = false; return; }
        if (Math.Abs(p.X - lastMouse.X) > 6 || Math.Abs(p.Y - lastMouse.Y) > 6) TryClose();
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
        if (filter != null) { Application.RemoveMessageFilter(filter); filter = null; }
        try { if (File.Exists(tempHtml)) File.Delete(tempHtml); } catch {}
        base.OnFormClosed(e);
        Application.Exit();
    }
}

// Global message filter: catches ALL keyboard/mouse messages before WebBrowser
class InputFilter : IMessageFilter {
    const int WM_KEYDOWN    = 0x0100;
    const int WM_SYSKEYDOWN = 0x0104;
    const int WM_LBUTTONDOWN= 0x0201;
    const int WM_RBUTTONDOWN= 0x0204;
    const int WM_MBUTTONDOWN= 0x0207;
    const int WM_MOUSEMOVE  = 0x0200;

    ScreensaverForm owner;
    public InputFilter(ScreensaverForm f) { owner = f; }

    public bool PreFilterMessage(ref Message m) {
        if (m.Msg == WM_KEYDOWN || m.Msg == WM_SYSKEYDOWN ||
            m.Msg == WM_LBUTTONDOWN || m.Msg == WM_RBUTTONDOWN || m.Msg == WM_MBUTTONDOWN) {
            owner.TryClose();
            return true;
        }
        if (m.Msg == WM_MOUSEMOVE) {
            int x = (int)(m.LParam.ToInt32() & 0xFFFF);
            int y = (int)((m.LParam.ToInt32() >> 16) & 0xFFFF);
            owner.OnMouseMoved(new Point(x, y));
        }
        return false;
    }
}

// ══════════════════════════════════════════════════════════════
//  SCREENSAVER HTML  (injected with selected champs + duration)
// ══════════════════════════════════════════════════════════════
static class ScreensaverHtml {
    public static string Get(string selectedKeysJs, int duration, bool allSkins) {
        return @"<!DOCTYPE html>
<html><head>
<meta http-equiv='X-UA-Compatible' content='IE=11'>
<meta charset='utf-8'>
<style>
* { margin:0; padding:0; box-sizing:border-box; }
html,body { width:100%; height:100%; overflow:hidden; background:#010a13; }
#slide-a,#slide-b { position:absolute;top:0;left:0;width:100%;height:100%;background-size:cover;background-position:center top;opacity:0;-webkit-transition:opacity 1.6s ease-in-out;transition:opacity 1.6s ease-in-out; }
.active { opacity:1 !important; }
#overlay { position:absolute;top:0;left:0;width:100%;height:100%;background:linear-gradient(to top,rgba(1,10,19,.88) 0%,transparent 38%);z-index:10;pointer-events:none; }
#info { position:absolute;bottom:64px;left:64px;z-index:20;opacity:0;-webkit-transition:opacity .9s,transform .9s;transition:opacity .9s,transform .9s;-webkit-transform:translateY(12px);transform:translateY(12px); }
#info.show { opacity:1;-webkit-transform:translateY(0);transform:translateY(0); }
#champ { font-size:52px;font-weight:700;color:#c8aa6e;letter-spacing:4px;text-transform:uppercase;line-height:1;font-family:Arial,sans-serif;text-shadow:0 2px 24px rgba(0,0,0,.95); }
#div   { width:56px;height:2px;background:#c8aa6e;margin:10px 0;opacity:.7; }
#skin  { font-size:14px;color:#9a8460;letter-spacing:5px;text-transform:uppercase;font-family:Arial,sans-serif;min-height:18px;text-shadow:0 1px 10px rgba(0,0,0,.85); }
#bar   { position:absolute;bottom:0;left:0;height:2px;width:0%;background:#c8aa6e;z-index:30;-webkit-transition:width linear;transition:width linear; }
#logo  { position:absolute;top:38px;right:52px;z-index:20;font-size:11px;letter-spacing:5px;color:rgba(200,170,110,.6);text-transform:uppercase;font-family:Arial,sans-serif; }
#load  { position:absolute;top:0;left:0;width:100%;height:100%;background:#010a13;z-index:100;display:flex;align-items:center;justify-content:center;-webkit-transition:opacity 1.2s;transition:opacity 1.2s; }
#load.out { opacity:0; }
#ltxt  { color:#7a6a50;font-size:12px;letter-spacing:4px;text-transform:uppercase;font-family:Arial,sans-serif; }
</style></head><body>
<div id='load'><div id='ltxt'>League Displays</div></div>
<div id='overlay'></div><div id='slide-a'></div><div id='slide-b'></div>
<div id='logo'>League Displays</div>
<div id='info'><div id='champ'></div><div id='div'></div><div id='skin'></div></div>
<div id='bar'></div>
<script>
var ALL_CHAMPS = [
  {k:'Aatrox',n:'Aatrox'},{k:'Ahri',n:'Ahri'},{k:'Akali',n:'Akali'},{k:'Akshan',n:'Akshan'},
  {k:'Alistar',n:'Alistar'},{k:'Ambessa',n:'Ambessa'},{k:'Amumu',n:'Amumu'},{k:'Anivia',n:'Anivia'},
  {k:'Annie',n:'Annie'},{k:'Aphelios',n:'Aphelios'},{k:'Ashe',n:'Ashe'},{k:'AurelionSol',n:'Aurelion Sol'},
  {k:'Aurora',n:'Aurora'},{k:'Azir',n:'Azir'},{k:'Bard',n:'Bard'},{k:'Belveth',n:'Bel Veth'},
  {k:'Blitzcrank',n:'Blitzcrank'},{k:'Brand',n:'Brand'},{k:'Braum',n:'Braum'},{k:'Briar',n:'Briar'},
  {k:'Caitlyn',n:'Caitlyn'},{k:'Camille',n:'Camille'},{k:'Cassiopeia',n:'Cassiopeia'},{k:'Chogath',n:'Cho Gath'},
  {k:'Corki',n:'Corki'},{k:'Darius',n:'Darius'},{k:'Diana',n:'Diana'},{k:'Draven',n:'Draven'},
  {k:'DrMundo',n:'Dr. Mundo'},{k:'Ekko',n:'Ekko'},{k:'Elise',n:'Elise'},{k:'Evelynn',n:'Evelynn'},
  {k:'Ezreal',n:'Ezreal'},{k:'Fiddlesticks',n:'Fiddlesticks'},{k:'Fiora',n:'Fiora'},{k:'Fizz',n:'Fizz'},
  {k:'Galio',n:'Galio'},{k:'Gangplank',n:'Gangplank'},{k:'Garen',n:'Garen'},{k:'Gnar',n:'Gnar'},
  {k:'Gragas',n:'Gragas'},{k:'Graves',n:'Graves'},{k:'Gwen',n:'Gwen'},{k:'Hecarim',n:'Hecarim'},
  {k:'Heimerdinger',n:'Heimerdinger'},{k:'Hwei',n:'Hwei'},{k:'Illaoi',n:'Illaoi'},{k:'Irelia',n:'Irelia'},
  {k:'Ivern',n:'Ivern'},{k:'Janna',n:'Janna'},{k:'JarvanIV',n:'Jarvan IV'},{k:'Jax',n:'Jax'},
  {k:'Jayce',n:'Jayce'},{k:'Jhin',n:'Jhin'},{k:'Jinx',n:'Jinx'},{k:'KSante',n:'K Sante'},
  {k:'Kaisa',n:'Kai Sa'},{k:'Kalista',n:'Kalista'},{k:'Karma',n:'Karma'},{k:'Karthus',n:'Karthus'},
  {k:'Kassadin',n:'Kassadin'},{k:'Katarina',n:'Katarina'},{k:'Kayle',n:'Kayle'},{k:'Kayn',n:'Kayn'},
  {k:'Kennen',n:'Kennen'},{k:'Khazix',n:'Kha Zix'},{k:'Kindred',n:'Kindred'},{k:'Kled',n:'Kled'},
  {k:'KogMaw',n:'Kog Maw'},{k:'Leblanc',n:'LeBlanc'},{k:'LeeSin',n:'Lee Sin'},{k:'Leona',n:'Leona'},
  {k:'Lillia',n:'Lillia'},{k:'Lissandra',n:'Lissandra'},{k:'Lucian',n:'Lucian'},{k:'Lulu',n:'Lulu'},
  {k:'Lux',n:'Lux'},{k:'Malphite',n:'Malphite'},{k:'Malzahar',n:'Malzahar'},{k:'Maokai',n:'Maokai'},
  {k:'MasterYi',n:'Master Yi'},{k:'Mel',n:'Mel'},{k:'Milio',n:'Milio'},{k:'MissFortune',n:'Miss Fortune'},
  {k:'MonkeyKing',n:'Wukong'},{k:'Mordekaiser',n:'Mordekaiser'},{k:'Morgana',n:'Morgana'},{k:'Naafiri',n:'Naafiri'},
  {k:'Nami',n:'Nami'},{k:'Nasus',n:'Nasus'},{k:'Nautilus',n:'Nautilus'},{k:'Neeko',n:'Neeko'},
  {k:'Nidalee',n:'Nidalee'},{k:'Nilah',n:'Nilah'},{k:'Nocturne',n:'Nocturne'},{k:'Nunu',n:'Nunu'},
  {k:'Olaf',n:'Olaf'},{k:'Orianna',n:'Orianna'},{k:'Ornn',n:'Ornn'},{k:'Pantheon',n:'Pantheon'},
  {k:'Poppy',n:'Poppy'},{k:'Pyke',n:'Pyke'},{k:'Qiyana',n:'Qiyana'},{k:'Quinn',n:'Quinn'},
  {k:'Rakan',n:'Rakan'},{k:'Rammus',n:'Rammus'},{k:'RekSai',n:'Rek Sai'},{k:'Rell',n:'Rell'},
  {k:'Renata',n:'Renata Glasc'},{k:'Renekton',n:'Renekton'},{k:'Rengar',n:'Rengar'},{k:'Riven',n:'Riven'},
  {k:'Rumble',n:'Rumble'},{k:'Ryze',n:'Ryze'},{k:'Samira',n:'Samira'},{k:'Sejuani',n:'Sejuani'},
  {k:'Senna',n:'Senna'},{k:'Seraphine',n:'Seraphine'},{k:'Sett',n:'Sett'},{k:'Shaco',n:'Shaco'},
  {k:'Shen',n:'Shen'},{k:'Shyvana',n:'Shyvana'},{k:'Singed',n:'Singed'},{k:'Sion',n:'Sion'},
  {k:'Sivir',n:'Sivir'},{k:'Skarner',n:'Skarner'},{k:'Smolder',n:'Smolder'},{k:'Sona',n:'Sona'},
  {k:'Soraka',n:'Soraka'},{k:'Swain',n:'Swain'},{k:'Sylas',n:'Sylas'},{k:'Syndra',n:'Syndra'},
  {k:'TahmKench',n:'Tahm Kench'},{k:'Taliyah',n:'Taliyah'},{k:'Talon',n:'Talon'},{k:'Taric',n:'Taric'},
  {k:'Teemo',n:'Teemo'},{k:'Thresh',n:'Thresh'},{k:'Tristana',n:'Tristana'},{k:'Trundle',n:'Trundle'},
  {k:'Tryndamere',n:'Tryndamere'},{k:'TwistedFate',n:'Twisted Fate'},{k:'Twitch',n:'Twitch'},
  {k:'Udyr',n:'Udyr'},{k:'Urgot',n:'Urgot'},{k:'Varus',n:'Varus'},{k:'Vayne',n:'Vayne'},
  {k:'Veigar',n:'Veigar'},{k:'Velkoz',n:'Vel Koz'},{k:'Vex',n:'Vex'},{k:'Vi',n:'Vi'},
  {k:'Viego',n:'Viego'},{k:'Viktor',n:'Viktor'},{k:'Vladimir',n:'Vladimir'},{k:'Volibear',n:'Volibear'},
  {k:'Warwick',n:'Warwick'},{k:'Xayah',n:'Xayah'},{k:'Xerath',n:'Xerath'},{k:'XinZhao',n:'Xin Zhao'},
  {k:'Yasuo',n:'Yasuo'},{k:'Yone',n:'Yone'},{k:'Yorick',n:'Yorick'},{k:'Yuumi',n:'Yuumi'},
  {k:'Zac',n:'Zac'},{k:'Zed',n:'Zed'},{k:'Zeri',n:'Zeri'},{k:'Ziggs',n:'Ziggs'},
  {k:'Zilean',n:'Zilean'},{k:'Zoe',n:'Zoe'},{k:'Zyra',n:'Zyra'}
];
var ENABLED = " + selectedKeysJs + @";
var DURATION = " + (duration * 1000) + @";
var ALL_SKINS = " + (allSkins ? "true" : "false") + @";
var IMG = 'https://ddragon.leagueoflegends.com/cdn/img/champion/splash/';

var CHAMPS = ENABLED.length > 0
  ? ALL_CHAMPS.filter(function(c){ return ENABLED.indexOf(c.k) >= 0; })
  : ALL_CHAMPS;

if (CHAMPS.length === 0) CHAMPS = ALL_CHAMPS;

function shuffle(a) {
  var r=a.slice();
  for(var i=r.length-1;i>0;i--){var j=Math.floor(Math.random()*(i+1));var t=r[i];r[i]=r[j];r[j]=t;}
  return r;
}

var playlist = shuffle(CHAMPS.map(function(c){return{k:c.k,num:0,name:c.n,skin:''};}));
var idx=0, curSlide, nxtSlide, timer=null;
var loadEl=document.getElementById('load');
var slideA=document.getElementById('slide-a');
var slideB=document.getElementById('slide-b');
var champEl=document.getElementById('champ');
var skinEl=document.getElementById('skin');
var infoEl=document.getElementById('info');
var barEl=document.getElementById('bar');
var kbEl=null, kbStart=0;
var KB_DUR=14000;
var KB_CFG=[{sx:1,ex:1.07,tx:0,ty:0,etx:-1.5,ety:-1},{sx:1.07,ex:1,tx:-1.5,ty:-1,etx:0,ety:0},{sx:1,ex:1.07,tx:0,ty:0,etx:1.5,ety:1},{sx:1.07,ex:1,tx:1.5,ty:1,etx:0,ety:0}];
var kbI=0;

function startKB(el){kbEl=el;kbStart=Date.now();kbI=(kbI+1)%KB_CFG.length;animKB();}
function animKB(){
  if(!kbEl)return;
  var p=Math.min((Date.now()-kbStart)/KB_DUR,1);
  var c=KB_CFG[kbI];
  var s=c.sx+(c.ex-c.sx)*p,tx=c.tx+(c.etx-c.tx)*p,ty=c.ty+(c.ety-c.ty)*p;
  var tr='scale('+s+') translate('+tx+'%,'+ty+'%)';
  kbEl.style.msTransform=tr;kbEl.style.WebkitTransform=tr;kbEl.style.transform=tr;
  if(p<1){if(window.requestAnimationFrame)requestAnimationFrame(animKB);else setTimeout(animKB,16);}
}

function preload(url,cb){var img=new Image();img.onload=function(){cb(true);};img.onerror=function(){cb(false);};img.src=url;}

function showSlide(i){
  var item=playlist[i%playlist.length];
  preload(IMG+item.k+'_'+item.num+'.jpg',function(ok){
    if(!ok){showSlide(i+1);return;}
    if(!curSlide){curSlide=slideA;nxtSlide=slideB;}
    nxtSlide.style.msTransform='';nxtSlide.style.WebkitTransform='';nxtSlide.style.transform='';
    nxtSlide.style.backgroundImage='url('+IMG+item.k+'_'+item.num+'.jpg)';
    nxtSlide.className='active';curSlide.className='';
    startKB(nxtSlide);
    var tmp=curSlide;curSlide=nxtSlide;nxtSlide=tmp;
    infoEl.className='';
    setTimeout(function(){champEl.innerHTML=item.name.toUpperCase();skinEl.innerHTML=item.skin||'';infoEl.className='show';},500);
    if(timer)clearTimeout(timer);
    barEl.style.WebkitTransition='none';barEl.style.transition='none';barEl.style.width='0%';
    setTimeout(function(){barEl.style.WebkitTransition='width '+DURATION+'ms linear';barEl.style.transition='width '+DURATION+'ms linear';barEl.style.width='100%';},30);
    timer=setTimeout(function(){idx++;showSlide(idx);},DURATION);
  });
}

setTimeout(function(){loadEl.className='out';setTimeout(function(){loadEl.style.display='none';},1300);showSlide(idx);},500);

if(ALL_SKINS){
  setTimeout(function(){
    var ci=0;
    function next(){if(ci>=CHAMPS.length)return;var c=CHAMPS[ci++];probe(c,1);setTimeout(next,150);}
    function probe(c,n){
      if(n>=30)return;
      var img=new Image();
      img.onload=function(){
        var at=Math.max(idx+5,Math.floor(Math.random()*playlist.length));
        playlist.splice(at,0,{k:c.k,num:n,name:c.n,skin:'Skin '+n});
        setTimeout(function(){probe(c,n+1);},50);
      };
      img.src=IMG+c.k+'_'+n+'.jpg';
    }
    next();
  },4000);
}
</script></body></html>";
    }
}

// ══════════════════════════════════════════════════════════════
//  EXTENSION HELPERS
// ══════════════════════════════════════════════════════════════
static class Extensions {
    public static int IndexOf<T>(this T[] arr, T val) {
        return Array.IndexOf(arr, val);
    }
}
