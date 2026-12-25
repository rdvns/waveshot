using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace WaveShot.Services;

public static class ImageExportService
{
    public static void CopyToClipboard(BitmapSource image)
    {
        if (image == null) return;

        // Retry briefly in case another app holds the clipboard lock
        for (int i = 0; i < 3; i++)
        {
            try
            {
                Clipboard.SetImage(image);
                return;
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                System.Threading.Thread.Sleep(30);
            }
        }
    }

    public static string SavePngAuto(BitmapSource image, string directory)
    {
        Directory.CreateDirectory(directory);
        string fileName = $"WaveShot_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png";
        string fullPath = Path.Combine(directory, fileName);

        int suffix = 1;
        while (File.Exists(fullPath))
        {
            fullPath = Path.Combine(directory, $"WaveShot_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_{suffix++}.png");
        }

        SavePng(image, fullPath);
        return fullPath;
    }

    public static void SavePng(BitmapSource image, string filePath)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));

        using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        encoder.Save(stream);
    }
}
