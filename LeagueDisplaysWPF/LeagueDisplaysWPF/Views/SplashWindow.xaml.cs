using System.Windows;
using System.Windows.Media.Animation;

namespace LeagueDisplaysWPF.Views;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Animate loading bar width from 0 → 300
        var anim = new DoubleAnimation(0, 300, TimeSpan.FromSeconds(1.8))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        LoadBar.BeginAnimation(WidthProperty, anim);

        // Fade-in window
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(400));
        BeginAnimation(OpacityProperty, fade);
    }

    public void SetStatus(string text) =>
        Dispatcher.Invoke(() => StatusText.Text = text);
}
