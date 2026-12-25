using System;
using System.Linq;
using System.Windows;
using WaveShot.Helpers;

namespace WaveShot.Services;

public sealed class ThemeService
{
    private const string DarkThemeUri = "Themes/DarkTheme.xaml";
    private const string LightThemeUri = "Themes/LightTheme.xaml";

    public bool IsDark { get; private set; } = true;

    public void ApplyTheme(bool isDark)
    {
        IsDark = isDark;
        var dictionaries = Application.Current.Resources.MergedDictionaries;

        var existingTheme = dictionaries.FirstOrDefault(d =>
            d.Source != null &&
            (d.Source.OriginalString.EndsWith(DarkThemeUri, StringComparison.OrdinalIgnoreCase) ||
             d.Source.OriginalString.EndsWith(LightThemeUri, StringComparison.OrdinalIgnoreCase)));

        var newDict = new ResourceDictionary
        {
            Source = new Uri(isDark ? DarkThemeUri : LightThemeUri, UriKind.Relative)
        };

        if (existingTheme != null)
        {
            int index = dictionaries.IndexOf(existingTheme);
            dictionaries[index] = newDict;
        }
        else
        {
            dictionaries.Insert(0, newDict);
        }

        foreach (Window win in Application.Current.Windows)
        {
            DpiHelper.ApplyWindows11Styling(win, isDark);
        }
    }
}
