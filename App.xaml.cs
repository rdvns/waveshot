using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WaveShot.Helpers;
using WaveShot.Services;
using WaveShot.Views;

namespace WaveShot;

public partial class App : Application
{
    private Mutex? _singleInstanceMutex;
    private SettingsService _settingsService = null!;
    private ThemeService _themeService = null!;
    private HotKeyHelper? _hotKeyHelper;
    private TrayIconHelper? _trayIconHelper;
    private SettingsWindow? _settingsWindow;
    private bool _isCapturing;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "WaveShot_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        _settingsService = new SettingsService();
        _themeService = new ThemeService();
        _themeService.ApplyTheme(_settingsService.Current.IsDarkTheme);

        _hotKeyHelper = new HotKeyHelper();
        _hotKeyHelper.HotKeyPressed += () => Dispatcher.BeginInvoke(StartRegionCapture);
        RegisterConfiguredHotKey();

        _trayIconHelper = new TrayIconHelper(
            $"WaveShot ({_settingsService.Current.FormatHotKeyDisplay()})",
            BuildTrayContextMenu());
        _trayIconHelper.LeftClicked += () => Dispatcher.BeginInvoke(StartRegionCapture);
    }

    private void RegisterConfiguredHotKey()
    {
        if (_hotKeyHelper == null) return;
        bool ok = _hotKeyHelper.Register(_settingsService.Current.HotKeyModifiers, _settingsService.Current.HotKey);
        if (!ok)
        {
            NotificationService.Show(
                "Kısayol kaydedilemedi",
                $"{_settingsService.Current.FormatHotKeyDisplay()} başka bir uygulama tarafından kullanılıyor.");
        }
    }

    private ContextMenu BuildTrayContextMenu()
    {
        var menu = new ContextMenu
        {
            Style = (Style)FindResource("ModernContextMenu")
        };

        var regionItem = CreateMenuItem("Alan Yakala", "\uE7A8", _settingsService.Current.FormatHotKeyDisplay(), StartRegionCapture);
        var fullItem = CreateMenuItem("Tam Ekran Yakala", "\uE740", null, CaptureFullScreen);
        var settingsItem = CreateMenuItem("Ayarlar", "\uE713", null, OpenSettings);
        var exitItem = CreateMenuItem("Çıkış", "\uE7E8", null, () => Shutdown());

        menu.Items.Add(regionItem);
        menu.Items.Add(fullItem);
        menu.Items.Add(new Separator { Style = (Style)FindResource("ModernMenuSeparator") });
        menu.Items.Add(settingsItem);
        menu.Items.Add(exitItem);

        return menu;
    }

    private MenuItem CreateMenuItem(string header, string iconGlyph, string? gesture, Action onClick)
    {
        var item = new MenuItem
        {
            Header = header,
            InputGestureText = gesture ?? string.Empty,
            Style = (Style)FindResource("ModernMenuItem"),
            Icon = new TextBlock
            {
                Text = iconGlyph,
                FontFamily = (FontFamily)FindResource("IconFont"),
                FontSize = 13.5,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        item.Click += (_, _) => onClick();
        return item;
    }

    private void StartRegionCapture()
    {
        if (_isCapturing) return;
        _isCapturing = true;

        try
        {
            CapturedScreen captured = ScreenCaptureHelper.CaptureVirtualScreen();
            var overlay = new RegionCaptureWindow(captured);
            overlay.ShowDialog();

            var result = overlay.Result;
            if (result.CroppedImage != null)
            {
                HandleCaptureAction(result);
            }
        }
        finally
        {
            _isCapturing = false;
            // Reclaim large frozen VirtualScreen buffer promptly to keep idle RAM minimal
            GC.Collect(2, GCCollectionMode.Optimized, blocking: false);
        }
    }

    private void HandleCaptureAction(RegionCaptureResult result)
    {
        var image = result.CroppedImage!;
        switch (result.Action)
        {
            case CaptureAction.Copy:
                ImageExportService.CopyToClipboard(image);
                NotificationService.Show("Panoya kopyalandı", $"{image.PixelWidth} × {image.PixelHeight} px");
                break;

            case CaptureAction.Save:
                string savedPath = ImageExportService.SavePngAuto(image, _settingsService.Current.SaveDirectory);
                if (_settingsService.Current.CopyAfterSave)
                {
                    ImageExportService.CopyToClipboard(image);
                }
                NotificationService.Show("Kaydedildi", Path.GetFileName(savedPath), savedPath);
                break;

            case CaptureAction.Pin:
                var pin = new PinWindow(image, _settingsService.Current.SaveDirectory, result.SelectionScreenTopLeftDip);
                pin.Show();
                break;

            case CaptureAction.Edit:
                var editor = new EditorWindow(image, _settingsService.Current);
                editor.Show();
                editor.Activate();
                break;
        }
    }

    private void CaptureFullScreen()
    {
        if (_isCapturing) return;
        _isCapturing = true;

        try
        {
            using var captured = ScreenCaptureHelper.CaptureVirtualScreen();
            if (captured.Image == null) return;

            string savedPath = ImageExportService.SavePngAuto(captured.Image, _settingsService.Current.SaveDirectory);
            ImageExportService.CopyToClipboard(captured.Image);
            NotificationService.Show("Tam ekran yakalandı", Path.GetFileName(savedPath), savedPath);
        }
        finally
        {
            _isCapturing = false;
            GC.Collect(2, GCCollectionMode.Optimized, blocking: false);
        }
    }

    private void OpenSettings()
    {
        if (_settingsWindow != null && _settingsWindow.IsLoaded)
        {
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(
            _settingsService,
            _themeService,
            onHotKeyChanged: () =>
            {
                RegisterConfiguredHotKey();
                _trayIconHelper?.UpdateContextMenu(BuildTrayContextMenu());
            });
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotKeyHelper?.Dispose();
        _trayIconHelper?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
