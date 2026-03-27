using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WeakestLink.Views;

[SupportedOSPlatform("windows")]
public partial class RegionCaptureOverlayWindow : Window
{
    private const double MinimumSelectionSize = 10;

    private readonly Rect _overlayBoundsDip;
    private readonly BitmapSource _screenshot;
    private readonly RectangleGeometry _selectionClip = new();

    private Point? _dragStartPoint;
    private Rect _selectionRect;

    public BitmapSource? SelectedBitmap { get; private set; }
    public Rect SelectedBoundsDip { get; private set; }

    public RegionCaptureOverlayWindow(Window ownerWindow, Rect overlayBoundsDip, BitmapSource screenshot)
    {
        ArgumentNullException.ThrowIfNull(ownerWindow);
        ArgumentNullException.ThrowIfNull(screenshot);

        InitializeComponent();

        _overlayBoundsDip = overlayBoundsDip;
        _screenshot = screenshot.IsFrozen
            ? screenshot
            : screenshot.CloneCurrentValue();

        if (_screenshot.CanFreeze && !_screenshot.IsFrozen)
        {
            _screenshot.Freeze();
        }

        Owner = ownerWindow;
        BaseImage.Source = _screenshot;
        SelectionImage.Source = _screenshot;
        SelectionImage.Clip = _selectionClip;
    }

    public static RegionCaptureResult? SelectArea(Window ownerWindow, Rect overlayBoundsDip, BitmapSource screenshot)
    {
        var overlay = new RegionCaptureOverlayWindow(ownerWindow, overlayBoundsDip, screenshot);
        if (overlay.ShowDialog() == true && overlay.SelectedBitmap is not null)
        {
            return new RegionCaptureResult(overlay.SelectedBitmap, overlay.SelectedBoundsDip);
        }

        return null;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Left = _overlayBoundsDip.Left;
        Top = _overlayBoundsDip.Top;
        Width = _overlayBoundsDip.Width;
        Height = _overlayBoundsDip.Height;
        Focus();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                DialogResult = false;
                Close();
                e.Handled = true;
                break;
            case Key.Enter:
                SelectedBitmap = CloneBitmap(_screenshot);
                SelectedBoundsDip = new Rect(0, 0, Width, Height);
                DialogResult = true;
                Close();
                e.Handled = true;
                break;
        }
    }

    private void CaptureSurface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = ClampPoint(e.GetPosition(CaptureSurface));
        _selectionRect = new Rect(_dragStartPoint.Value, _dragStartPoint.Value);
        CaptureSurface.CaptureMouse();
        UpdateSelectionVisuals();
    }

    private void CaptureSurface_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragStartPoint is null)
        {
            return;
        }

        _selectionRect = NormalizeRect(_dragStartPoint.Value, ClampPoint(e.GetPosition(CaptureSurface)));
        UpdateSelectionVisuals();
    }

    private void CaptureSurface_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragStartPoint is null)
        {
            return;
        }

        _selectionRect = NormalizeRect(_dragStartPoint.Value, ClampPoint(e.GetPosition(CaptureSurface)));
        _dragStartPoint = null;
        CaptureSurface.ReleaseMouseCapture();

        if (_selectionRect.Width < MinimumSelectionSize || _selectionRect.Height < MinimumSelectionSize)
        {
            ResetSelection();
            TxtInstructions.Text = "Область слишком маленькая. Потяните прямоугольник ещё раз.";
            return;
        }

        SelectedBitmap = CropSelection(_selectionRect);
        SelectedBoundsDip = _selectionRect;
        DialogResult = true;
        Close();
    }

    private void CaptureSurface_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ResetSelection()
    {
        _selectionRect = Rect.Empty;
        UpdateSelectionVisuals();
    }

    private void UpdateSelectionVisuals()
    {
        if (_selectionRect.IsEmpty || _selectionRect.Width <= 0 || _selectionRect.Height <= 0)
        {
            _selectionClip.Rect = Rect.Empty;
            SelectionBorder.Visibility = Visibility.Collapsed;
            SelectionInfoBorder.Visibility = Visibility.Collapsed;
            return;
        }

        _selectionClip.Rect = _selectionRect;

        SelectionBorder.Visibility = Visibility.Visible;
        SelectionBorder.Width = _selectionRect.Width;
        SelectionBorder.Height = _selectionRect.Height;
        Canvas.SetLeft(SelectionBorder, _selectionRect.Left);
        Canvas.SetTop(SelectionBorder, _selectionRect.Top);

        var selectionPixels = ToPixelRect(_selectionRect);
        TxtSelectionInfo.Text = $"{selectionPixels.Width} × {selectionPixels.Height}";
        SelectionInfoBorder.Visibility = Visibility.Visible;
        Canvas.SetLeft(SelectionInfoBorder, _selectionRect.Left);
        Canvas.SetTop(SelectionInfoBorder, Math.Max(12, _selectionRect.Top - 34));
    }

    private BitmapSource CropSelection(Rect selectionRect)
    {
        var pixelRect = ToPixelRect(selectionRect);
        var cropped = new CroppedBitmap(_screenshot, pixelRect);
        cropped.Freeze();
        return cropped;
    }

    private Int32Rect ToPixelRect(Rect selectionRect)
    {
        var scaleX = _screenshot.PixelWidth / Math.Max(1, CaptureSurface.ActualWidth);
        var scaleY = _screenshot.PixelHeight / Math.Max(1, CaptureSurface.ActualHeight);

        var x = Math.Clamp((int)Math.Floor(selectionRect.X * scaleX), 0, _screenshot.PixelWidth - 1);
        var y = Math.Clamp((int)Math.Floor(selectionRect.Y * scaleY), 0, _screenshot.PixelHeight - 1);
        var width = Math.Max(1, (int)Math.Ceiling(selectionRect.Width * scaleX));
        var height = Math.Max(1, (int)Math.Ceiling(selectionRect.Height * scaleY));

        width = Math.Min(width, _screenshot.PixelWidth - x);
        height = Math.Min(height, _screenshot.PixelHeight - y);

        return new Int32Rect(x, y, width, height);
    }

    private Point ClampPoint(Point point)
    {
        return new Point(
            Math.Clamp(point.X, 0, Math.Max(0, CaptureSurface.ActualWidth)),
            Math.Clamp(point.Y, 0, Math.Max(0, CaptureSurface.ActualHeight)));
    }

    private static Rect NormalizeRect(Point start, Point end)
    {
        return new Rect(
            new Point(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y)),
            new Point(Math.Max(start.X, end.X), Math.Max(start.Y, end.Y)));
    }

    private static BitmapSource CloneBitmap(BitmapSource source)
    {
        var clone = source.IsFrozen
            ? source.Clone()
            : source.CloneCurrentValue();

        if (clone.CanFreeze && !clone.IsFrozen)
        {
            clone.Freeze();
        }

        return clone;
    }
}

public sealed record RegionCaptureResult(BitmapSource Bitmap, Rect SelectionBoundsDip);
