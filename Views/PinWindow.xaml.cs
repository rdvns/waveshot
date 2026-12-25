using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WaveShot.Services;

namespace WaveShot.Views;

public partial class PinWindow : Window
{
    private const double OuterMargin = 28.0; // 14px margin on each side for shadow
    private BitmapSource? _image;
    private readonly string _saveDirectory;
    private readonly double _baseWidth;
    private readonly double _baseHeight;
    private double _zoom = 1.0;
    private readonly DispatcherTimer _zoomBadgeTimer;

    public PinWindow(BitmapSource image, string saveDirectory, Point? initialTopLeftDip = null)
    {
        InitializeComponent();
        _image = image;
        _saveDirectory = saveDirectory;

        PinnedImage.Source = image;

        // Size according to logical DIPs (clamped reasonably if huge)
        _baseWidth = Math.Max(48, image.PixelWidth);
        _baseHeight = Math.Max(48, image.PixelHeight);

        var maxW = SystemParameters.PrimaryScreenWidth * 0.75;
        var maxH = SystemParameters.PrimaryScreenHeight * 0.75;
        if (_baseWidth > maxW || _baseHeight > maxH)
        {
            double ratio = Math.Min(maxW / _baseWidth, maxH / _baseHeight);
            _baseWidth *= ratio;
            _baseHeight *= ratio;
        }

        Width = _baseWidth + OuterMargin;
        Height = _baseHeight + OuterMargin;

        if (initialTopLeftDip.HasValue)
        {
            Left = initialTopLeftDip.Value.X - 14;
            Top = initialTopLeftDip.Value.Y - 14;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        _zoomBadgeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(850) };
        _zoomBadgeTimer.Tick += (_, _) =>
        {
            _zoomBadgeTimer.Stop();
            ZoomBadge.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
        };

        Closed += (_, _) =>
        {
            _zoomBadgeTimer.Stop();
            PinnedImage.Source = null;
            _image = null;
        };
    }

    private void PinBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            Close();
            return;
        }

        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void Window_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        double factor = e.Delta > 0 ? 1.1 : 0.9;
        double nextZoom = Math.Clamp(_zoom * factor, 0.25, 4.0);
        if (Math.Abs(nextZoom - _zoom) < 0.001) return;

        double oldW = Width;
        double oldH = Height;
        _zoom = nextZoom;

        double newW = _baseWidth * _zoom + OuterMargin;
        double newH = _baseHeight * _zoom + OuterMargin;

        // Keep window centered during zoom
        Left -= (newW - oldW) / 2.0;
        Top -= (newH - oldH) / 2.0;
        Width = newW;
        Height = newH;

        ZoomText.Text = $"{Math.Round(_zoom * 100)}%";
        ZoomBadge.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(100)));
        _zoomBadgeTimer.Stop();
        _zoomBadgeTimer.Start();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            CopyImage();
        }
        else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SaveImage();
        }
    }

    private void CopyMenuItem_Click(object sender, RoutedEventArgs e) => CopyImage();
    private void SaveMenuItem_Click(object sender, RoutedEventArgs e) => SaveImage();
    private void Opacity100_Click(object sender, RoutedEventArgs e) => Opacity = 1.0;
    private void Opacity80_Click(object sender, RoutedEventArgs e) => Opacity = 0.80;
    private void Opacity50_Click(object sender, RoutedEventArgs e) => Opacity = 0.50;
    private void CloseMenuItem_Click(object sender, RoutedEventArgs e) => Close();

    private void CopyImage()
    {
        if (_image == null) return;
        ImageExportService.CopyToClipboard(_image);
        NotificationService.Show("Panoya kopyalandı", "Sabitlenmiş ekran görüntüsü");
    }

    private void SaveImage()
    {
        if (_image == null) return;
        string path = ImageExportService.SavePngAuto(_image, _saveDirectory);
        NotificationService.Show("Kaydedildi", System.IO.Path.GetFileName(path), path);
    }
}
