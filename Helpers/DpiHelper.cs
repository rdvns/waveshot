using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace WaveShot.Helpers;

public readonly record struct PhysicalRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
}

public static class DpiHelper
{
    /// <summary>
    /// Returns the full virtual screen bounds in physical pixels across all monitors.
    /// </summary>
    public static PhysicalRect GetVirtualScreenBounds()
    {
        int x = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
        int y = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
        int w = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
        int h = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);
        return new PhysicalRect(x, y, w, h);
    }

    /// <summary>
    /// Returns the work area (in WPF DIPs) of the monitor currently containing the mouse cursor.
    /// </summary>
    public static Rect GetMonitorWorkAreaAtCursor()
    {
        NativeMethods.GetCursorPos(out var pt);
        return GetMonitorWorkAreaAtPoint(pt.X, pt.Y);
    }

    public static Rect GetMonitorWorkAreaAtPoint(int physicalX, int physicalY)
    {
        var pt = new NativeMethods.POINT { X = physicalX, Y = physicalY };
        IntPtr hMon = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);

        var mi = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        if (!NativeMethods.GetMonitorInfo(hMon, ref mi))
        {
            return SystemParameters.WorkArea;
        }

        double scaleX = 1.0, scaleY = 1.0;
        if (NativeMethods.GetDpiForMonitor(hMon, NativeMethods.MDT_EFFECTIVE_DPI, out uint dpiX, out uint dpiY) == 0 && dpiX > 0 && dpiY > 0)
        {
            scaleX = dpiX / 96.0;
            scaleY = dpiY / 96.0;
        }

        return new Rect(
            mi.rcWork.Left / scaleX,
            mi.rcWork.Top / scaleY,
            mi.rcWork.Width / scaleX,
            mi.rcWork.Height / scaleY);
    }

    public static (double ScaleX, double ScaleY) GetWindowDpiScale(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd != IntPtr.Zero)
        {
            uint dpi = NativeMethods.GetDpiForWindow(hwnd);
            if (dpi > 0)
            {
                double scale = dpi / 96.0;
                return (scale, scale);
            }
        }

        var source = PresentationSource.FromVisual(window);
        if (source?.CompositionTarget != null)
        {
            var m = source.CompositionTarget.TransformToDevice;
            return (m.M11, m.M22);
        }

        return (1.0, 1.0);
    }

    /// <summary>
    /// Positions a WPF window at exact physical pixel coordinates (ideal for spanning multi-monitor virtual screens).
    /// </summary>
    public static void SetWindowPhysicalBounds(Window window, PhysicalRect bounds, bool topmost = true)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        NativeMethods.SetWindowPos(
            hwnd,
            topmost ? NativeMethods.HWND_TOPMOST : IntPtr.Zero,
            bounds.X,
            bounds.Y,
            bounds.Width,
            bounds.Height,
            NativeMethods.SWP_SHOWWINDOW);
    }

    public static void ApplyWindows11Styling(Window window, bool darkMode)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int useDark = darkMode ? 1 : 0;
        NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));

        int cornerPref = NativeMethods.DWMWCP_ROUND;
        NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));
    }
}
