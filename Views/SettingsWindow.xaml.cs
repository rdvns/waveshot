using System;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using WaveShot.Helpers;
using WaveShot.Services;

namespace WaveShot.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly ThemeService _themeService;
    private readonly Action _onHotKeyChanged;
    private bool _initializing = true;
    private bool _recordingHotKey;

    public SettingsWindow(SettingsService settingsService, ThemeService themeService, Action onHotKeyChanged)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _themeService = themeService;
        _onHotKeyChanged = onHotKeyChanged;

        DarkThemeCheck.IsChecked = _settingsService.Current.IsDarkTheme;
        HotKeyButton.Content = _settingsService.Current.FormatHotKeyDisplay();
        SaveDirText.Text = _settingsService.Current.SaveDirectory;
        CopyAfterSaveCheck.IsChecked = _settingsService.Current.CopyAfterSave;
        _initializing = false;

        SourceInitialized += (_, _) => DpiHelper.ApplyWindows11Styling(this, _settingsService.Current.IsDarkTheme);
    }

    private void DarkThemeCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        bool isDark = DarkThemeCheck.IsChecked == true;
        _settingsService.Current.IsDarkTheme = isDark;
        _settingsService.Save();
        _themeService.ApplyTheme(isDark);
    }

    private void CopyAfterSaveCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        _settingsService.Current.CopyAfterSave = CopyAfterSaveCheck.IsChecked == true;
        _settingsService.Save();
    }

    private void BrowseFolderBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Ekran Görüntüsü Kayıt Klasörünü Seçin",
            InitialDirectory = _settingsService.Current.SaveDirectory
        };

        if (dialog.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
        {
            _settingsService.Current.SaveDirectory = dialog.FolderName;
            _settingsService.Save();
            SaveDirText.Text = dialog.FolderName;
        }
    }

    private void HotKeyButton_Click(object sender, RoutedEventArgs e)
    {
        _recordingHotKey = !_recordingHotKey;
        if (_recordingHotKey)
        {
            HotKeyButton.Content = "Tuşlara basın...";
            HotKeyHintText.Text = "Yeni kısayol kombinasyonuna basın (ESC iptal)";
        }
        else
        {
            CancelHotKeyRecording();
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_recordingHotKey)
        {
            if (e.Key == Key.Escape) Close();
            return;
        }

        e.Handled = true;
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            CancelHotKeyRecording();
            return;
        }

        // Ignore standalone modifier presses
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
        {
            return;
        }

        ModifierKeys mods = Keyboard.Modifiers;
        if (mods == ModifierKeys.None)
        {
            HotKeyHintText.Text = "En az bir değiştirici tuş (Ctrl/Shift/Alt) kullanın";
            return;
        }

        _settingsService.Current.HotKeyModifiers = mods;
        _settingsService.Current.HotKey = key;
        _settingsService.Save();

        _recordingHotKey = false;
        HotKeyButton.Content = _settingsService.Current.FormatHotKeyDisplay();
        HotKeyHintText.Text = "Global kısayol güncellendi";
        _onHotKeyChanged();
    }

    private void CancelHotKeyRecording()
    {
        _recordingHotKey = false;
        HotKeyButton.Content = _settingsService.Current.FormatHotKeyDisplay();
        HotKeyHintText.Text = "Global kısayol tüm uygulamalarda çalışır";
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
}
