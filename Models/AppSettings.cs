using System;
using System.IO;
using System.Windows.Input;

namespace WaveShot.Models;

public sealed class AppSettings
{
    public bool IsDarkTheme { get; set; } = true;

    public string SaveDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        "Screenshots");

    public ModifierKeys HotKeyModifiers { get; set; } = ModifierKeys.Control | ModifierKeys.Shift;

    public Key HotKey { get; set; } = Key.S;

    public bool CopyAfterSave { get; set; } = false;

    public string FormatHotKeyDisplay()
    {
        var parts = new System.Collections.Generic.List<string>();
        if (HotKeyModifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (HotKeyModifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (HotKeyModifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (HotKeyModifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(HotKey.ToString());
        return string.Join(" + ", parts);
    }
}
