using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WaveShot.Helpers;

namespace WaveShot.Views;

public partial class ToastWindow : Window
{
    private readonly string? _filePathToOpen;
    private readonly DispatcherTimer _dismissTimer;
    private bool _closing;

    public ToastWindow(string title, string? subtitle = null, string? filePathToOpen = null)
    {
        InitializeComponent();
        _filePathToOpen = filePathToOpen;

        TitleText.Text = title;
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            SubtitleText.Text = subtitle;
            SubtitleText.Visibility = Visibility.Visible;
        }

        Opacity = 0;

        _dismissTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2600) };
        _dismissTimer.Tick += (_, _) => BeginClose();

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var workArea = DpiHelper.GetMonitorWorkAreaAtCursor();
        Left = workArea.Right - ActualWidth - 6;
        Top = workArea.Bottom - ActualHeight - 6;

        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var slideIn = new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        BeginAnimation(OpacityProperty, fadeIn);
        SlideTransform.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, slideIn);

        _dismissTimer.Start();
    }

    private void ToastCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_filePathToOpen))
        {
            try
            {
                Process.Start("explorer.exe", $"/select,\"{_filePathToOpen}\"");
            }
            catch
            {
                // Ignore shell launch errors
            }
        }
        BeginClose();
    }

    private void BeginClose()
    {
        if (_closing) return;
        _closing = true;
        _dismissTimer.Stop();

        var fadeOut = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        fadeOut.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fadeOut);
    }
}
