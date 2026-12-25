using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;

namespace WaveShot.Helpers;

/// <summary>
/// Ultra-lightweight native Win32 System Tray icon using Shell_NotifyIconW (zero WinForms dependency).
/// </summary>
public sealed class TrayIconHelper : IDisposable
{
    private const uint TrayIconId = 1;
    private HwndSource? _hwndSource;
    private IntPtr _hIcon;
    private bool _added;
    private bool _disposed;
    private ContextMenu? _contextMenu;

    public event Action? LeftClicked;

    public TrayIconHelper(string tooltip, ContextMenu contextMenu)
    {
        _contextMenu = contextMenu;

        var parameters = new HwndSourceParameters("WaveShot_TrayHost")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0
        };
        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);

        _hIcon = CreateModernTrayIcon();

        var data = new NativeMethods.NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.NOTIFYICONDATA>(),
            hWnd = _hwndSource.Handle,
            uID = TrayIconId,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP,
            uCallbackMessage = NativeMethods.WM_TRAYICON,
            hIcon = _hIcon,
            szTip = tooltip
        };

        _added = NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_ADD, ref data);
    }

    public void UpdateContextMenu(ContextMenu contextMenu)
    {
        _contextMenu = contextMenu;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_TRAYICON)
        {
            int mouseMsg = lParam.ToInt32() & 0xFFFF;
            if (mouseMsg == NativeMethods.WM_RBUTTONUP || mouseMsg == NativeMethods.WM_CONTEXTMENU)
            {
                handled = true;
                ShowContextMenu();
            }
            else if (mouseMsg == NativeMethods.WM_LBUTTONUP || mouseMsg == NativeMethods.WM_LBUTTONDBLCLK)
            {
                handled = true;
                LeftClicked?.Invoke();
            }
        }
        return IntPtr.Zero;
    }

    private void ShowContextMenu()
    {
        if (_contextMenu == null || _hwndSource == null) return;

        NativeMethods.SetForegroundWindow(_hwndSource.Handle);
        _contextMenu.Placement = PlacementMode.MousePoint;
        _contextMenu.IsOpen = true;
    }

    /// <summary>
    /// Generates a crisp 32x32 ARGB rounded-square aperture icon in memory via GDI CreateIconIndirect.
    /// </summary>
    private static unsafe IntPtr CreateModernTrayIcon()
    {
        const int size = 32;
        var bih = new NativeMethods.BITMAPINFOHEADER
        {
            biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
            biWidth = size,
            biHeight = -size, // top-down DIB
            biPlanes = 1,
            biBitCount = 32,
            biCompression = 0 // BI_RGB
        };

        IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
        IntPtr hColor = IntPtr.Zero;
        IntPtr hMask = IntPtr.Zero;

        try
        {
            hColor = NativeMethods.CreateDIBSection(screenDc, ref bih, 0, out IntPtr bits, IntPtr.Zero, 0);
            uint* pixels = (uint*)bits;

            double cx = (size - 1) / 2.0;
            double cy = (size - 1) / 2.0;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Rounded square SDF
                    double dx = Math.Abs(x - cx) - 10.0;
                    double dy = Math.Abs(y - cy) - 10.0;
                    double distRect = Math.Sqrt(Math.Max(dx, 0) * Math.Max(dx, 0) + Math.Max(dy, 0) * Math.Max(dy, 0))
                                      + Math.Min(Math.Max(dx, dy), 0) - 5.0;

                    if (distRect <= 0.6)
                    {
                        double alpha = Math.Clamp(0.6 - distRect, 0, 1);
                        double distCenter = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

                        // Clean gradient (blue-indigo to cyan) with crisp white viewfinder ring & dot
                        double t = (x + y) / (double)(2 * size);
                        byte r = (byte)(37 + t * 22);
                        byte g = (byte)(99 + t * 80);
                        byte b = (byte)(235 + t * 15);

                        // Inner lens ring (radius ~7.2, thickness ~2.0) or center dot (radius ~2.6)
                        if (Math.Abs(distCenter - 7.0) < 1.35 || distCenter < 2.6)
                        {
                            r = 255;
                            g = 255;
                            b = 255;
                        }

                        byte a = (byte)(alpha * 255);
                        // Premultiplied BGRA
                        pixels[y * size + x] = (uint)((a << 24) | ((r * a / 255) << 16) | ((g * a / 255) << 8) | (b * a / 255));
                    }
                    else
                    {
                        pixels[y * size + x] = 0;
                    }
                }
            }

            hMask = NativeMethods.CreateCompatibleBitmap(screenDc, size, size);

            var iconInfo = new NativeMethods.ICONINFO
            {
                fIcon = true,
                hbmColor = hColor,
                hbmMask = hMask
            };

            return NativeMethods.CreateIconIndirect(ref iconInfo);
        }
        finally
        {
            if (hColor != IntPtr.Zero) NativeMethods.DeleteObject(hColor);
            if (hMask != IntPtr.Zero) NativeMethods.DeleteObject(hMask);
            if (screenDc != IntPtr.Zero) NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_added && _hwndSource != null && _hwndSource.Handle != IntPtr.Zero)
        {
            var data = new NativeMethods.NOTIFYICONDATA
            {
                cbSize = (uint)Marshal.SizeOf<NativeMethods.NOTIFYICONDATA>(),
                hWnd = _hwndSource.Handle,
                uID = TrayIconId
            };
            NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_DELETE, ref data);
            _added = false;
        }

        if (_hIcon != IntPtr.Zero)
        {
            NativeMethods.DestroyIcon(_hIcon);
            _hIcon = IntPtr.Zero;
        }

        if (_hwndSource != null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource.Dispose();
            _hwndSource = null;
        }
    }
}
