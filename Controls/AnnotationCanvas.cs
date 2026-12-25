using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WaveShot.Models;

namespace WaveShot.Controls;

public sealed class AnnotationCanvas : FrameworkElement
{
    private BitmapSource? _baseImage;
    private byte[]? _bgraPixels;
    private int _stride;

    private readonly List<AnnotationItem> _items = new();
    private AnnotationItem? _activeItem;
    private bool _isDrawing;

    public AnnotationTool ActiveTool { get; set; } = AnnotationTool.Arrow;
    public Color ActiveColor { get; set; } = Color.FromRgb(239, 68, 68);
    public double ActiveThickness { get; set; } = 4.0;

    public int AnnotationCount => _items.Count;

    public event Action? AnnotationsChanged;
    public event Action<Point>? TextPlacementRequested;

    public AnnotationCanvas()
    {
        ClipToBounds = true;
    }

    public void SetImage(BitmapSource image)
    {
        _baseImage = image;
        Width = image.PixelWidth;
        Height = image.PixelHeight;

        BitmapSource bgra = image.Format == PixelFormats.Bgra32
            ? image
            : new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);

        _stride = bgra.PixelWidth * 4;
        _bgraPixels = new byte[_stride * bgra.PixelHeight];
        bgra.CopyPixels(_bgraPixels, _stride, 0);

        InvalidateVisual();
    }

    public void ReleaseImage()
    {
        _baseImage = null;
        _bgraPixels = null;
        _items.Clear();
        _activeItem = null;
        InvalidateVisual();
    }

    public void AddTextAnnotation(Point position, string text, Color color, double fontSize = 22)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        _items.Add(new AnnotationItem
        {
            Tool = AnnotationTool.Text,
            StartPoint = position,
            EndPoint = position,
            Color = color,
            Text = text,
            FontSize = fontSize
        });

        AnnotationsChanged?.Invoke();
        InvalidateVisual();
    }

    public void Undo()
    {
        if (_items.Count == 0) return;
        _items.RemoveAt(_items.Count - 1);
        AnnotationsChanged?.Invoke();
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (_baseImage == null || ActiveTool == AnnotationTool.None) return;

        Point pos = e.GetPosition(this);

        if (ActiveTool == AnnotationTool.Text)
        {
            TextPlacementRequested?.Invoke(pos);
            return;
        }

        _isDrawing = true;
        _activeItem = new AnnotationItem
        {
            Tool = ActiveTool,
            StartPoint = pos,
            EndPoint = pos,
            Color = ActiveColor,
            Thickness = ActiveTool == AnnotationTool.Highlighter ? 22.0 : ActiveThickness,
            PixelBlockSize = Math.Max(8, (int)Math.Round(Math.Min(Width, Height) / 48.0))
        };

        if (ActiveTool == AnnotationTool.Highlighter)
        {
            _activeItem.Points.Add(pos);
        }

        CaptureMouse();
        InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_isDrawing || _activeItem == null) return;

        Point pos = ClampToBounds(e.GetPosition(this));
        _activeItem.EndPoint = pos;

        if (_activeItem.Tool == AnnotationTool.Highlighter)
        {
            if (_activeItem.Points.Count == 0 ||
                (_activeItem.Points[^1] - pos).Length >= 2.0)
            {
                _activeItem.Points.Add(pos);
            }
        }

        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!_isDrawing || _activeItem == null) return;

        _isDrawing = false;
        ReleaseMouseCapture();

        Point pos = ClampToBounds(e.GetPosition(this));
        _activeItem.EndPoint = pos;

        bool valid = _activeItem.Tool == AnnotationTool.Highlighter
            ? _activeItem.Points.Count >= 2
            : (_activeItem.EndPoint - _activeItem.StartPoint).Length >= 4.0;

        if (valid)
        {
            _items.Add(_activeItem);
            AnnotationsChanged?.Invoke();
        }

        _activeItem = null;
        InvalidateVisual();
    }

    private Point ClampToBounds(Point pt) =>
        new(Math.Clamp(pt.X, 0, Width), Math.Clamp(pt.Y, 0, Height));

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        RenderToContext(dc);
    }

    public void RenderToContext(DrawingContext dc)
    {
        if (_baseImage == null) return;

        dc.DrawImage(_baseImage, new Rect(0, 0, Width, Height));

        foreach (var item in _items)
            DrawAnnotation(dc, item);

        if (_activeItem != null)
            DrawAnnotation(dc, _activeItem);
    }

    private void DrawAnnotation(DrawingContext dc, AnnotationItem item)
    {
        switch (item.Tool)
        {
            case AnnotationTool.Rectangle:
                DrawRectangle(dc, item);
                break;
            case AnnotationTool.Arrow:
                DrawArrow(dc, item);
                break;
            case AnnotationTool.Highlighter:
                DrawHighlighter(dc, item);
                break;
            case AnnotationTool.Pixelate:
                DrawPixelate(dc, item);
                break;
            case AnnotationTool.Text:
                DrawText(dc, item);
                break;
        }
    }

    private static void DrawRectangle(DrawingContext dc, AnnotationItem item)
    {
        Rect rect = item.GetBounds();
        if (rect.Width < 1 || rect.Height < 1) return;

        var brush = new SolidColorBrush(item.Color);
        var pen = new Pen(brush, item.Thickness) { LineJoin = PenLineJoin.Round };
        dc.DrawRoundedRectangle(null, pen, rect, 4, 4);
    }

    private static void DrawArrow(DrawingContext dc, AnnotationItem item)
    {
        Vector dir = item.EndPoint - item.StartPoint;
        double length = dir.Length;
        if (length < 4) return;

        dir.Normalize();
        Vector perp = new(-dir.Y, dir.X);

        double headLength = Math.Clamp(item.Thickness * 4.5, 14, 28);
        double headWidth = headLength * 0.65;

        Point shaftEnd = item.EndPoint - dir * (headLength * 0.72);
        Point leftWing = item.EndPoint - dir * headLength + perp * (headWidth / 2.0);
        Point rightWing = item.EndPoint - dir * headLength - perp * (headWidth / 2.0);

        var brush = new SolidColorBrush(item.Color);
        var pen = new Pen(brush, item.Thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Flat
        };

        dc.DrawLine(pen, item.StartPoint, shaftEnd);

        var headGeo = new StreamGeometry();
        using (var ctx = headGeo.Open())
        {
            ctx.BeginFigure(item.EndPoint, isFilled: true, isClosed: true);
            ctx.LineTo(leftWing, true, false);
            ctx.LineTo(rightWing, true, false);
        }
        headGeo.Freeze();
        dc.DrawGeometry(brush, null, headGeo);
    }

    private static void DrawHighlighter(DrawingContext dc, AnnotationItem item)
    {
        if (item.Points.Count < 2) return;

        var highlightColor = Color.FromArgb(105, item.Color.R, item.Color.G, item.Color.B);
        var pen = new Pen(new SolidColorBrush(highlightColor), item.Thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(item.Points[0], isFilled: false, isClosed: false);
            ctx.PolyLineTo(item.Points.GetRange(1, item.Points.Count - 1), true, true);
        }
        geo.Freeze();
        dc.DrawGeometry(null, pen, geo);
    }

    private void DrawPixelate(DrawingContext dc, AnnotationItem item)
    {
        if (_baseImage == null || _bgraPixels == null) return;

        Rect bounds = item.GetBounds();
        int rx = Math.Clamp((int)Math.Floor(bounds.X), 0, _baseImage.PixelWidth - 1);
        int ry = Math.Clamp((int)Math.Floor(bounds.Y), 0, _baseImage.PixelHeight - 1);
        int rw = Math.Clamp((int)Math.Ceiling(bounds.Width), 0, _baseImage.PixelWidth - rx);
        int rh = Math.Clamp((int)Math.Ceiling(bounds.Height), 0, _baseImage.PixelHeight - ry);

        if (rw < 2 || rh < 2) return;

        int block = Math.Max(6, item.PixelBlockSize);
        int imgW = _baseImage.PixelWidth;
        int imgH = _baseImage.PixelHeight;

        for (int by = ry; by < ry + rh; by += block)
        {
            int bh = Math.Min(block, ry + rh - by);
            for (int bx = rx; bx < rx + rw; bx += block)
            {
                int bw = Math.Min(block, rx + rw - bx);

                long sumR = 0, sumG = 0, sumB = 0;
                int count = 0;

                // Sample every 2nd pixel inside the block for speed
                int step = Math.Max(1, block / 4);
                for (int sy = by; sy < by + bh && sy < imgH; sy += step)
                {
                    int rowOffset = sy * _stride;
                    for (int sx = bx; sx < bx + bw && sx < imgW; sx += step)
                    {
                        int idx = rowOffset + sx * 4;
                        sumB += _bgraPixels[idx];
                        sumG += _bgraPixels[idx + 1];
                        sumR += _bgraPixels[idx + 2];
                        count++;
                    }
                }

                if (count > 0)
                {
                    var avgColor = Color.FromRgb((byte)(sumR / count), (byte)(sumG / count), (byte)(sumB / count));
                    var brush = new SolidColorBrush(avgColor);
                    dc.DrawRectangle(brush, null, new Rect(bx, by, bw, bh));
                }
            }
        }
    }

    private static void DrawText(DrawingContext dc, AnnotationItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Text)) return;

        var typeface = new Typeface(new FontFamily("Segoe UI Variable, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        // Subtle shadow for readability
        var shadowText = new FormattedText(
            item.Text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            item.FontSize,
            new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)),
            1.0);

        var mainText = new FormattedText(
            item.Text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            item.FontSize,
            new SolidColorBrush(item.Color),
            1.0);

        dc.DrawText(shadowText, new Point(item.StartPoint.X + 1.5, item.StartPoint.Y + 1.5));
        dc.DrawText(mainText, item.StartPoint);
    }
}
