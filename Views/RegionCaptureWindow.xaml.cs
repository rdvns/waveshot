using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using WaveShot.Helpers;

namespace WaveShot.Views;

public enum CaptureAction
{
    Cancel,
    Copy,
    Save,
    Pin,
    Edit
}

public sealed record RegionCaptureResult(CaptureAction Action, BitmapSource? CroppedImage, Point SelectionScreenTopLeftDip);

public partial class RegionCaptureWindow : Window
{
    private readonly CapturedScreen _captured;
    private bool _isDragging;
    private bool _hasSelection;
    private Point _dragStart;
    private Rect _selectionDip;

    public RegionCaptureResult Result { get; private set; } = new(CaptureAction.Cancel, null, default);

    public RegionCaptureWindow(CapturedScreen captured)
    {
        InitializeComponent();
        _captured = captured;
        FrozenScreenImage.Source = _captured.Image;

        SourceInitialized += (_, _) =>
        {
            DpiHelper.SetWindowPhysicalBounds(this, _captured.Bounds, topmost: true);
        };

        Loaded += (_, _) =>
        {
            FullScreenGeo.Rect = new Rect(0, 0, RootCanvas.ActualWidth, RootCanvas.ActualHeight);
            PositionHintPill();
            Activate();
            Focus();
        };

        SizeChanged += (_, _) =>
        {
            if (RootCanvas.ActualWidth > 0 && RootCanvas.ActualHeight > 0)
            {
                FullScreenGeo.Rect = new Rect(0, 0, RootCanvas.ActualWidth, RootCanvas.ActualHeight);
            }
        };

        Closed += (_, _) =>
        {
            FrozenScreenImage.Source = null;
            _captured.Dispose();
        };
    }

    private void PositionHintPill()
    {
        HintPill.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        // Place centered near top of the primary monitor area
        double x = (RootCanvas.ActualWidth - HintPill.DesiredSize.Width) / 2.0;
        Canvas.SetLeft(HintPill, Math.Max(16, x));
        Canvas.SetTop(HintPill, 28);
    }

    private void RootCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Ignore clicks on the floating action bar itself
        if (IsDescendantOf(e.OriginalSource as DependencyObject, ActionPillBar))
            return;

        _isDragging = true;
        _hasSelection = false;
        _dragStart = e.GetPosition(RootCanvas);

        HintPill.Visibility = Visibility.Collapsed;
        ActionPillBar.Visibility = Visibility.Collapsed;
        SelectionBorder.Visibility = Visibility.Visible;
        DimensionBadge.Visibility = Visibility.Visible;

        UpdateSelection(_dragStart, _dragStart);
        RootCanvas.CaptureMouse();
    }

    private void RootCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging) return;
        UpdateSelection(_dragStart, e.GetPosition(RootCanvas));
    }

    private void RootCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        RootCanvas.ReleaseMouseCapture();

        UpdateSelection(_dragStart, e.GetPosition(RootCanvas));

        if (_selectionDip.Width >= 6 && _selectionDip.Height >= 6)
        {
            _hasSelection = true;
            ShowActionPillBar();
        }
        else
        {
            // Too small — reset
            _hasSelection = false;
            SelectionCutoutGeo.Rect = Rect.Empty;
            SelectionBorder.Visibility = Visibility.Collapsed;
            DimensionBadge.Visibility = Visibility.Collapsed;
            ActionPillBar.Visibility = Visibility.Collapsed;
            HintPill.Visibility = Visibility.Visible;
        }
    }

    private void RootCanvas_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        CancelAndClose();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CancelAndClose();
        }
        else if (_hasSelection && (e.Key == Key.Enter || (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)))
        {
            CompleteWith(CaptureAction.Copy);
        }
        else if (_hasSelection && e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            CompleteWith(CaptureAction.Save);
        }
    }

    private void UpdateSelection(Point start, Point current)
    {
        double clampedX = Math.Clamp(current.X, 0, RootCanvas.ActualWidth);
        double clampedY = Math.Clamp(current.Y, 0, RootCanvas.ActualHeight);

        double x = Math.Min(start.X, clampedX);
        double y = Math.Min(start.Y, clampedY);
        double w = Math.Abs(clampedX - start.X);
        double h = Math.Abs(clampedY - start.Y);

        _selectionDip = new Rect(x, y, w, h);
        SelectionCutoutGeo.Rect = _selectionDip;

        Canvas.SetLeft(SelectionBorder, x);
        Canvas.SetTop(SelectionBorder, y);
        SelectionBorder.Width = Math.Max(1, w);
        SelectionBorder.Height = Math.Max(1, h);

        var phys = DipRectToPhysicalRect(_selectionDip);
        DimensionText.Text = $"{phys.Width} × {phys.Height}";

        DimensionBadge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double badgeW = DimensionBadge.DesiredSize.Width;
        double badgeH = DimensionBadge.DesiredSize.Height;

        double badgeX = Math.Clamp(x, 8, Math.Max(8, RootCanvas.ActualWidth - badgeW - 8));
        double badgeY = y - badgeH - 8;
        if (badgeY < 8) badgeY = y + 8;

        Canvas.SetLeft(DimensionBadge, badgeX);
        Canvas.SetTop(DimensionBadge, badgeY);
    }

    private void ShowActionPillBar()
    {
        ActionPillBar.Visibility = Visibility.Visible;
        ActionPillBar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        double barW = ActionPillBar.DesiredSize.Width;
        double barH = ActionPillBar.DesiredSize.Height;

        double barX = _selectionDip.Left + (_selectionDip.Width - barW) / 2.0;
        barX = Math.Clamp(barX, 12, Math.Max(12, RootCanvas.ActualWidth - barW - 12));

        double barY = _selectionDip.Bottom + 12;
        if (barY + barH > RootCanvas.ActualHeight - 12)
        {
            // Try above selection
            double aboveY = _selectionDip.Top - barH - 12;
            barY = aboveY >= 12 ? aboveY : Math.Max(12, _selectionDip.Bottom - barH - 12);
        }

        Canvas.SetLeft(ActionPillBar, barX);
        Canvas.SetTop(ActionPillBar, barY);

        // Smooth fade + subtle scale entrance
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        ActionPillBar.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease });
        PillScaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.94, 1.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
        PillScaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.94, 1.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
    }

    private Int32Rect DipRectToPhysicalRect(Rect dipRect)
    {
        if (RootCanvas.ActualWidth <= 0 || RootCanvas.ActualHeight <= 0)
            return new Int32Rect(0, 0, 1, 1);

        double scaleX = _captured.Bounds.Width / RootCanvas.ActualWidth;
        double scaleY = _captured.Bounds.Height / RootCanvas.ActualHeight;

        int px = (int)Math.Round(dipRect.X * scaleX);
        int py = (int)Math.Round(dipRect.Y * scaleY);
        int pw = Math.Max(1, (int)Math.Round(dipRect.Width * scaleX));
        int ph = Math.Max(1, (int)Math.Round(dipRect.Height * scaleY));

        return new Int32Rect(px, py, pw, ph);
    }

    private void CompleteWith(CaptureAction action)
    {
        if (!_hasSelection || _captured.Image == null)
        {
            CancelAndClose();
            return;
        }

        Int32Rect cropRect = DipRectToPhysicalRect(_selectionDip);
        BitmapSource cropped = ScreenCaptureHelper.CropDetached(_captured.Image, cropRect);

        var topLeftScreen = new Point(Left + _selectionDip.Left, Top + _selectionDip.Top);
        Result = new RegionCaptureResult(action, cropped, topLeftScreen);
        Close();
    }

    private void CancelAndClose()
    {
        Result = new RegionCaptureResult(CaptureAction.Cancel, null, default);
        Close();
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e) => CompleteWith(CaptureAction.Copy);
    private void SaveButton_Click(object sender, RoutedEventArgs e) => CompleteWith(CaptureAction.Save);
    private void PinButton_Click(object sender, RoutedEventArgs e) => CompleteWith(CaptureAction.Pin);
    private void EditButton_Click(object sender, RoutedEventArgs e) => CompleteWith(CaptureAction.Edit);
    private void CancelButton_Click(object sender, RoutedEventArgs e) => CancelAndClose();

    private static bool IsDescendantOf(DependencyObject? child, DependencyObject parent)
    {
        while (child != null)
        {
            if (ReferenceEquals(child, parent)) return true;
            child = VisualTreeHelper.GetParent(child);
        }
        return false;
    }
}
