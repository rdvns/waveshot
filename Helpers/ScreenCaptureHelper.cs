using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WaveShot.Helpers;

/// <summary>
/// Holds a captured virtual screen image and its physical bounds.
/// Releases references on Dispose so large multi-monitor buffers are reclaimed immediately.
/// </summary>
public sealed class CapturedScreen : IDisposable
{
    public BitmapSource? Image { get; private set; }
    public PhysicalRect Bounds { get; }

    public CapturedScreen(BitmapSource image, PhysicalRect bounds)
    {
        Image = image;
        Bounds = bounds;
    }

    public void Dispose()
    {
        Image = null;
    }
}

public static class ScreenCaptureHelper
{
    /// <summary>
    /// Captures the entire virtual screen (all monitors) in native physical pixels using Win32 GDI BitBlt.
    /// Deterministically releases every GDI handle (HDC, HBITMAP) immediately after copying into a frozen WPF BitmapSource.
    /// </summary>
    public static CapturedScreen CaptureVirtualScreen()
    {
        var bounds = DpiHelper.GetVirtualScreenBounds();
        var bitmap = CapturePhysicalRegion(bounds);
        return new CapturedScreen(bitmap, bounds);
    }

    public static BitmapSource CapturePhysicalRegion(PhysicalRect rect)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(rect), "Capture region must have positive width and height.");

        IntPtr desktopDc = IntPtr.Zero;
        IntPtr memoryDc = IntPtr.Zero;
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr oldBitmap = IntPtr.Zero;

        try
        {
            desktopDc = NativeMethods.GetDC(IntPtr.Zero);
            memoryDc = NativeMethods.CreateCompatibleDC(desktopDc);
            hBitmap = NativeMethods.CreateCompatibleBitmap(desktopDc, rect.Width, rect.Height);
            oldBitmap = NativeMethods.SelectObject(memoryDc, hBitmap);

            NativeMethods.BitBlt(
                memoryDc, 0, 0, rect.Width, rect.Height,
                desktopDc, rect.X, rect.Y,
                NativeMethods.SRCCOPY | NativeMethods.CAPTUREBLT);

            BitmapSource source = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());

            // Copy into an independent Bgra32 buffer so no HBITMAP dependency lingers
            var detached = CopyDetached(source);
            detached.Freeze();
            return detached;
        }
        finally
        {
            if (oldBitmap != IntPtr.Zero && memoryDc != IntPtr.Zero)
                NativeMethods.SelectObject(memoryDc, oldBitmap);
            if (hBitmap != IntPtr.Zero)
                NativeMethods.DeleteObject(hBitmap);
            if (memoryDc != IntPtr.Zero)
                NativeMethods.DeleteDC(memoryDc);
            if (desktopDc != IntPtr.Zero)
                NativeMethods.ReleaseDC(IntPtr.Zero, desktopDc);
        }
    }

    /// <summary>
    /// Crops a sub-region into a standalone frozen BitmapSource that does NOT retain a reference to the source bitmap.
    /// </summary>
    public static BitmapSource CropDetached(BitmapSource source, Int32Rect cropRect)
    {
        int x = Math.Clamp(cropRect.X, 0, Math.Max(0, source.PixelWidth - 1));
        int y = Math.Clamp(cropRect.Y, 0, Math.Max(0, source.PixelHeight - 1));
        int w = Math.Clamp(cropRect.Width, 1, source.PixelWidth - x);
        int h = Math.Clamp(cropRect.Height, 1, source.PixelHeight - y);

        var safeRect = new Int32Rect(x, y, w, h);

        BitmapSource bgraSource = source.Format == PixelFormats.Bgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);

        int stride = w * 4;
        byte[] pixels = new byte[stride * h];
        bgraSource.CopyPixels(safeRect, pixels, stride, 0);

        var result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }

    private static BitmapSource CopyDetached(BitmapSource source)
    {
        BitmapSource bgra = source.Format == PixelFormats.Bgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);

        int w = bgra.PixelWidth;
        int h = bgra.PixelHeight;
        int stride = w * 4;
        byte[] pixels = new byte[stride * h];
        bgra.CopyPixels(pixels, stride, 0);

        return BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
    }
}
