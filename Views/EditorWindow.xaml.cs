using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using WaveShot.Helpers;
using WaveShot.Models;
using WaveShot.Services;

namespace WaveShot.Views;

public partial class EditorWindow : Window
{
    private BitmapSource? _sourceImage;
    private readonly AppSettings _settings;
    private readonly BeautifyOptions _beautify = new();
    private Point _pendingTextPosition;

    public EditorWindow(BitmapSource image, AppSettings settings)
    {
        InitializeComponent();
        _sourceImage = image;
        _settings = settings;

        AnnotCanvas.SetImage(image);
        AnnotCanvas.AnnotationsChanged += () => UndoBtn.IsEnabled = AnnotCanvas.AnnotationCount > 0;
        AnnotCanvas.TextPlacementRequested += OnTextPlacementRequested;

        BuildGradientSwatches();
        ApplyBeautifyPreview();

        SourceInitialized += (_, _) => DpiHelper.ApplyWindows11Styling(this, _settings.IsDarkTheme);

        Closed += (_, _) =>
        {
            AnnotCanvas.ReleaseImage();
            _sourceImage = null;
        };
    }

    private void BuildGradientSwatches()
    {
        GradientGrid.Children.Clear();
        foreach (var preset in GradientPreset.Presets)
        {
            var swatchBorder = new Border
            {
                Width = 44,
                Height = 32,
                CornerRadius = new CornerRadius(8),
                Background = preset.CreateBrush(),
                BorderThickness = new Thickness(preset.Id == _beautify.Preset.Id ? 2 : 1),
                BorderBrush = preset.Id == _beautify.Preset.Id
                    ? Brushes.White
                    : new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                Margin = new Thickness(3),
                Cursor = Cursors.Hand,
                ToolTip = preset.Name,
                Tag = preset
            };

            swatchBorder.MouseLeftButtonUp += (_, _) =>
            {
                _beautify.Preset = preset;
                _beautify.Enabled = true;
                BeautifyEnabledCheck.IsChecked = true;
                UpdateSwatchSelection();
                ApplyBeautifyPreview();
            };

            GradientGrid.Children.Add(swatchBorder);
        }
    }

    private void UpdateSwatchSelection()
    {
        foreach (var child in GradientGrid.Children)
        {
            if (child is Border b && b.Tag is GradientPreset preset)
            {
                bool selected = preset.Id == _beautify.Preset.Id;
                b.BorderThickness = new Thickness(selected ? 2 : 1);
                b.BorderBrush = selected
                    ? Brushes.White
                    : new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
            }
        }
    }

    private void ApplyBeautifyPreview()
    {
        if (!IsLoaded && PaddingSlider == null) return;

        if (_beautify.Enabled)
        {
            BeautifyBackdrop.Background = _beautify.Preset.CreateBrush();
            BeautifyBackdrop.Padding = new Thickness(_beautify.Padding);
            BeautifyBackdrop.CornerRadius = new CornerRadius(12);

            double r = _beautify.CornerRadius;
            ImageClipBorder.CornerRadius = new CornerRadius(r);
            ImageClipBorder.Clip = CreateRoundedClip(AnnotCanvas.Width, AnnotCanvas.Height, r);

            ImageShadowLayer.CornerRadius = new CornerRadius(r);
            ImageShadowLayer.Visibility = _beautify.DropShadow ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            BeautifyBackdrop.Background = Brushes.Transparent;
            BeautifyBackdrop.Padding = new Thickness(0);
            BeautifyBackdrop.CornerRadius = new CornerRadius(0);
            ImageClipBorder.CornerRadius = new CornerRadius(0);
            ImageClipBorder.Clip = null;
            ImageShadowLayer.Visibility = Visibility.Collapsed;
        }
    }

    private static Geometry CreateRoundedClip(double width, double height, double radius)
    {
        if (radius <= 0) return new RectangleGeometry(new Rect(0, 0, width, height));
        var geo = new RectangleGeometry(new Rect(0, 0, width, height), radius, radius);
        geo.Freeze();
        return geo;
    }

    private void ToolButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton clicked || clicked.Tag is not string toolTag) return;

        foreach (var btn in new[] { ArrowToolBtn, RectToolBtn, HighlighterToolBtn, PixelateToolBtn, TextToolBtn })
        {
            btn.IsChecked = ReferenceEquals(btn, clicked);
        }

        AnnotCanvas.ActiveTool = toolTag switch
        {
            "Arrow" => AnnotationTool.Arrow,
            "Rectangle" => AnnotationTool.Rectangle,
            "Highlighter" => AnnotationTool.Highlighter,
            "Pixelate" => AnnotationTool.Pixelate,
            "Text" => AnnotationTool.Text,
            _ => AnnotationTool.None
        };
    }

    private void ColorSwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string hex)
        {
            AnnotCanvas.ActiveColor = (Color)ColorConverter.ConvertFromString(hex);
        }
    }

    private void UndoBtn_Click(object sender, RoutedEventArgs e)
    {
        AnnotCanvas.Undo();
    }

    private void BeautifyToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        bool open = BeautifyToggleBtn.IsChecked == true;
        BeautifyPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;

        if (open && !_beautify.Enabled)
        {
            _beautify.Enabled = true;
            BeautifyEnabledCheck.IsChecked = true;
            ApplyBeautifyPreview();
        }
    }

    private void BeautifySetting_Changed(object sender, RoutedEventArgs e)
    {
        if (BeautifyEnabledCheck == null || ShadowCheck == null) return;
        _beautify.Enabled = BeautifyEnabledCheck.IsChecked == true;
        _beautify.DropShadow = ShadowCheck.IsChecked == true;
        ApplyBeautifyPreview();
    }

    private void BeautifySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (PaddingSlider == null || RadiusSlider == null) return;
        _beautify.Padding = Math.Round(PaddingSlider.Value);
        _beautify.CornerRadius = Math.Round(RadiusSlider.Value);

        if (PaddingValueText != null) PaddingValueText.Text = $"{(int)_beautify.Padding} px";
        if (RadiusValueText != null) RadiusValueText.Text = $"{(int)_beautify.CornerRadius} px";

        ApplyBeautifyPreview();
    }

    private void OnTextPlacementRequested(Point imagePos)
    {
        _pendingTextPosition = imagePos;
        InlineTextBox.Text = string.Empty;
        TextInputOverlay.Visibility = Visibility.Visible;
        InlineTextBox.Focus();
    }

    private void InlineTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitPendingText();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            TextInputOverlay.Visibility = Visibility.Collapsed;
            e.Handled = true;
        }
    }

    private void CommitTextBtn_Click(object sender, RoutedEventArgs e) => CommitPendingText();
    private void CancelTextBtn_Click(object sender, RoutedEventArgs e) => TextInputOverlay.Visibility = Visibility.Collapsed;

    private void CommitPendingText()
    {
        string text = InlineTextBox.Text.Trim();
        TextInputOverlay.Visibility = Visibility.Collapsed;
        if (!string.IsNullOrEmpty(text))
        {
            double fontSize = Math.Clamp(Math.Min(AnnotCanvas.Width, AnnotCanvas.Height) * 0.045, 18, 44);
            AnnotCanvas.AddTextAnnotation(_pendingTextPosition, text, AnnotCanvas.ActiveColor, fontSize);
        }
    }

    private BitmapSource RenderFinalBitmap()
    {
        int imgW = (int)AnnotCanvas.Width;
        int imgH = (int)AnnotCanvas.Height;

        if (!_beautify.Enabled)
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                AnnotCanvas.RenderToContext(dc);
            }
            var rtb = new RenderTargetBitmap(imgW, imgH, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();
            return rtb;
        }

        int pad = (int)Math.Round(_beautify.Padding);
        int totalW = imgW + pad * 2;
        int totalH = imgH + pad * 2;
        double radius = _beautify.CornerRadius;

        // Render screenshot + annotations first
        var contentDv = new DrawingVisual();
        using (var cdc = contentDv.RenderOpen())
        {
            AnnotCanvas.RenderToContext(cdc);
        }
        var contentBitmap = new RenderTargetBitmap(imgW, imgH, 96, 96, PixelFormats.Pbgra32);
        contentBitmap.Render(contentDv);
        contentBitmap.Freeze();

        // Compose Beautify backdrop + soft drop shadow + rounded screenshot
        var container = new Grid
        {
            Width = totalW,
            Height = totalH,
            Background = _beautify.Preset.CreateBrush()
        };

        if (_beautify.DropShadow)
        {
            var shadowHost = new Border
            {
                Width = imgW,
                Height = imgH,
                CornerRadius = new CornerRadius(radius),
                Background = Brushes.Black,
                Effect = new DropShadowEffect
                {
                    BlurRadius = 36,
                    ShadowDepth = 12,
                    Direction = 270,
                    Opacity = 0.48,
                    Color = Colors.Black
                }
            };
            container.Children.Add(shadowHost);
        }

        var clippedImage = new Border
        {
            Width = imgW,
            Height = imgH,
            CornerRadius = new CornerRadius(radius),
            Clip = CreateRoundedClip(imgW, imgH, radius),
            Child = new Image
            {
                Source = contentBitmap,
                Width = imgW,
                Height = imgH,
                Stretch = Stretch.Fill
            }
        };
        container.Children.Add(clippedImage);

        container.Measure(new Size(totalW, totalH));
        container.Arrange(new Rect(0, 0, totalW, totalH));
        container.UpdateLayout();

        var finalRtb = new RenderTargetBitmap(totalW, totalH, 96, 96, PixelFormats.Pbgra32);
        finalRtb.Render(container);
        finalRtb.Freeze();
        return finalRtb;
    }

    private void CopyBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_sourceImage == null) return;
        var finalImg = RenderFinalBitmap();
        ImageExportService.CopyToClipboard(finalImg);
        NotificationService.Show("Panoya kopyalandı", $"{finalImg.PixelWidth} × {finalImg.PixelHeight} px");
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_sourceImage == null) return;
        var finalImg = RenderFinalBitmap();
        string path = ImageExportService.SavePngAuto(finalImg, _settings.SaveDirectory);
        if (_settings.CopyAfterSave)
        {
            ImageExportService.CopyToClipboard(finalImg);
        }
        NotificationService.Show("Kaydedildi", Path.GetFileName(path), path);
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (TextInputOverlay.Visibility == Visibility.Visible) return;

        if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control)
        {
            AnnotCanvas.Undo();
            e.Handled = true;
        }
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            CopyBtn_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SaveBtn_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
