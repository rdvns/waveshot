using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace WaveShot.Models;

public enum AnnotationTool
{
    None,
    Arrow,
    Rectangle,
    Highlighter,
    Pixelate,
    Text
}

public sealed class AnnotationItem
{
    public AnnotationTool Tool { get; init; }
    public Point StartPoint { get; set; }
    public Point EndPoint { get; set; }
    public List<Point> Points { get; } = new();
    public Color Color { get; init; } = Color.FromRgb(239, 68, 68);
    public double Thickness { get; init; } = 3.5;
    public string Text { get; set; } = string.Empty;
    public double FontSize { get; init; } = 20;
    public int PixelBlockSize { get; init; } = 12;

    public Rect GetBounds()
    {
        double x = System.Math.Min(StartPoint.X, EndPoint.X);
        double y = System.Math.Min(StartPoint.Y, EndPoint.Y);
        double w = System.Math.Abs(EndPoint.X - StartPoint.X);
        double h = System.Math.Abs(EndPoint.Y - StartPoint.Y);
        return new Rect(x, y, w, h);
    }
}
