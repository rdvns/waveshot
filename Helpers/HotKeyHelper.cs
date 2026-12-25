using System;
using System.Windows.Input;
using System.Windows.Interop;

namespace WaveShot.Helpers;

public sealed class HotKeyHelper : IDisposable
{
    private const int RegionHotKeyId = 0x5753; // "WS"
    private HwndSource? _hwndSource;
    private bool _isRegistered;
    private bool _disposed;

    public event Action? HotKeyPressed;

    public HotKeyHelper()
    {
        var parameters = new HwndSourceParameters("WaveShot_HotKeyHost")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0
        };

        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);
    }

    public bool Register(ModifierKeys modifiers, Key key)
    {
        Unregister();

        if (_hwndSource == null || _hwndSource.Handle == IntPtr.Zero || key == Key.None)
            return false;

        uint fsModifiers = NativeMethods.MOD_NOREPEAT;
        if (modifiers.HasFlag(ModifierKeys.Control)) fsModifiers |= NativeMethods.MOD_CONTROL;
        if (modifiers.HasFlag(ModifierKeys.Shift)) fsModifiers |= NativeMethods.MOD_SHIFT;
        if (modifiers.HasFlag(ModifierKeys.Alt)) fsModifiers |= NativeMethods.MOD_ALT;
        if (modifiers.HasFlag(ModifierKeys.Windows)) fsModifiers |= NativeMethods.MOD_WIN;

        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        _isRegistered = NativeMethods.RegisterHotKey(_hwndSource.Handle, RegionHotKeyId, fsModifiers, vk);
        return _isRegistered;
    }

    public void Unregister()
    {
        if (_isRegistered && _hwndSource != null && _hwndSource.Handle != IntPtr.Zero)
        {
            NativeMethods.UnregisterHotKey(_hwndSource.Handle, RegionHotKeyId);
            _isRegistered = false;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == RegionHotKeyId)
        {
            handled = true;
            HotKeyPressed?.Invoke();
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        Unregister();
        if (_hwndSource != null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource.Dispose();
            _hwndSource = null;
        }
    }
}
