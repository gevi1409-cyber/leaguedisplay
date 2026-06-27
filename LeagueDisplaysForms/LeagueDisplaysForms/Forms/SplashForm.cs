namespace LeagueDisplaysForms.Forms;

public partial class SplashForm : Form
{
    public SplashForm()
    {
        InitializeComponent();
        Load += OnLoad;
    }

    void OnLoad(object? s, EventArgs e)
    {
        // Animate progress bar so it fills in ~3.2 s regardless of panel width.
        // 3200 ms / 20 ms interval = 160 ticks → step = Width / 160.
        var t = new System.Windows.Forms.Timer { Interval = 20 };
        int w = 0;
        t.Tick += (_, _) =>
        {
            int step = Math.Max(3, pnlProgress.Width / 160);
            w += step;
            if (w >= pnlProgress.Width) { w = pnlProgress.Width; t.Stop(); }
            pnlBar.Width = w;
        };
        t.Start();
    }

    public void SetStatus(string text) => lblStatus.Text = text;
}
