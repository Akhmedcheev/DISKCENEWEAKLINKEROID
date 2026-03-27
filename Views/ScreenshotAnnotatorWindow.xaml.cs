using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;

namespace WeakestLink.Views;

public partial class ScreenshotAnnotatorWindow : Window
{
    private const double ThinStrokeThickness = 3;
    private const double MediumStrokeThickness = 6;
    private const double BoldStrokeThickness = 10;
    private const double ArrowHeadLength = 22;
    private const double ArrowHeadAngle = Math.PI / 7;
    private const double NumberBadgeSize = 36;
    private const double TextPaddingX = 12;
    private const double TextPaddingY = 8;
    private const double TextMaxWidth = 420;

    private BitmapSource _baseBitmap;
    private readonly string _screenshotFolder;
    private readonly string _filePrefix;
    private readonly Action<string>? _statusSink;
    private readonly List<ScreenshotAnnotation> _annotations = [];
    private readonly Stack<AnnotatorSnapshot> _history = [];
    private readonly Dictionary<Button, AnnotatorTool> _toolButtonMap = [];
    private readonly Dictionary<Button, Color> _colorButtonMap = [];
    private readonly Dictionary<Button, double> _thicknessButtonMap = [];
    private readonly ScaleTransform _workspaceScale = new(1, 1);
    private readonly ScreenshotAnnotatorOverlayContext? _overlayContext;

    private AnnotatorTool _currentTool = AnnotatorTool.Move;
    private Color _currentColor = Color.FromRgb(255, 179, 0);
    private double _currentStrokeThickness = MediumStrokeThickness;
    private Point? _dragStartPoint;
    private ScreenshotAnnotation? _previewAnnotation;
    private int _selectedAnnotationIndex = -1;
    private int _movingAnnotationIndex = -1;
    private Point? _moveStartPoint;
    private ScreenshotAnnotation? _moveBaselineAnnotation;
    private bool _moveHistoryCaptured;
    private int _nextNumber = 1;
    private double _zoom = 1;
    private double _baseScale = 1;

    public ScreenshotAnnotatorWindow(
        BitmapSource screenshot,
        string screenshotFolder,
        string filePrefix,
        Action<string>? statusSink = null,
        ScreenshotAnnotatorOverlayContext? overlayContext = null)
    {
        ArgumentNullException.ThrowIfNull(screenshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(screenshotFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePrefix);

        InitializeComponent();

        _baseBitmap = screenshot.IsFrozen
            ? screenshot
            : screenshot.CloneCurrentValue();
        if (_baseBitmap.CanFreeze && !_baseBitmap.IsFrozen)
        {
            _baseBitmap.Freeze();
        }

        _screenshotFolder = screenshotFolder;
        _filePrefix = filePrefix;
        _statusSink = statusSink;
        _overlayContext = overlayContext;

        WorkspaceHost.LayoutTransform = _workspaceScale;
        ApplyBaseBitmap(_baseBitmap);

        _toolButtonMap[BtnToolMove] = AnnotatorTool.Move;
        _toolButtonMap[BtnToolCrop] = AnnotatorTool.Crop;
        _toolButtonMap[BtnToolArrow] = AnnotatorTool.Arrow;
        _toolButtonMap[BtnToolLine] = AnnotatorTool.Line;
        _toolButtonMap[BtnToolRectangle] = AnnotatorTool.Rectangle;
        _toolButtonMap[BtnToolNumber] = AnnotatorTool.Number;
        _toolButtonMap[BtnToolText] = AnnotatorTool.Text;

        _colorButtonMap[BtnColorAmber] = Color.FromRgb(255, 179, 0);
        _colorButtonMap[BtnColorRed] = Color.FromRgb(255, 0, 0);
        _colorButtonMap[BtnColorTeal] = Color.FromRgb(0, 209, 195);
        _colorButtonMap[BtnColorBlue] = Color.FromRgb(63, 140, 255);
        _colorButtonMap[BtnColorWhite] = Color.FromRgb(243, 246, 252);
        _thicknessButtonMap[BtnThicknessThin] = ThinStrokeThickness;
        _thicknessButtonMap[BtnThicknessMedium] = MediumStrokeThickness;
        _thicknessButtonMap[BtnThicknessBold] = BoldStrokeThickness;

        UpdateToolSelectionVisuals();
        UpdateColorSelectionVisuals();
        UpdateThicknessSelectionVisuals();
        UpdateActionState();
        UpdateZoomState();
    }

    private void ApplyBaseBitmap(BitmapSource bitmap)
    {
        _baseBitmap = CloneBitmap(bitmap);
        ScreenshotImage.Source = _baseBitmap;
        ScreenshotImage.Width = _baseBitmap.PixelWidth;
        ScreenshotImage.Height = _baseBitmap.PixelHeight;
        DrawingCanvas.Width = _baseBitmap.PixelWidth;
        DrawingCanvas.Height = _baseBitmap.PixelHeight;
        WorkspaceHost.Width = _baseBitmap.PixelWidth;
        WorkspaceHost.Height = _baseBitmap.PixelHeight;
        TxtImageMeta.Text = $"{_baseBitmap.PixelWidth} × {_baseBitmap.PixelHeight}";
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

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_overlayContext is not null)
        {
            ConfigureOverlayMode();
        }
        else
        {
            FitWindowToAvailableBounds();
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(ZoomToFit));
    }

    private void WorkspaceScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
        {
            return;
        }

        if (e.Delta > 0)
        {
            SetZoom(_zoom * 1.12);
        }
        else
        {
            SetZoom(_zoom / 1.12);
        }

        e.Handled = true;
    }

    private void BtnZoomIn_Click(object sender, RoutedEventArgs e)
    {
        SetZoom(_zoom * 1.15);
    }

    private void BtnZoomOut_Click(object sender, RoutedEventArgs e)
    {
        SetZoom(_zoom / 1.15);
    }

    private void BtnZoomFit_Click(object sender, RoutedEventArgs e)
    {
        ZoomToFit();
    }

    private void BtnZoomReset_Click(object sender, RoutedEventArgs e)
    {
        SetZoom(1);
    }

    private void BtnTool_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !_toolButtonMap.TryGetValue(button, out var tool))
        {
            return;
        }

        _currentTool = tool;
        UpdateToolSelectionVisuals();
    }

    private void BtnColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !_colorButtonMap.TryGetValue(button, out var color))
        {
            return;
        }

        _currentColor = color;
        UpdateColorSelectionVisuals();
    }

    private void BtnThickness_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !_thicknessButtonMap.TryGetValue(button, out var thickness))
        {
            return;
        }

        _currentStrokeThickness = thickness;
        UpdateThicknessSelectionVisuals();
        SetStatus($"Толщина пометки: {_currentStrokeThickness:0} px.");
    }

    private void BtnUndo_Click(object sender, RoutedEventArgs e)
    {
        if (_history.Count == 0)
        {
            return;
        }

        RestoreSnapshot(_history.Pop());
        SetStatus("Последнее действие отменено.");
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        if (_annotations.Count == 0)
        {
            return;
        }

        PushHistory();
        _annotations.Clear();
        _previewAnnotation = null;
        _dragStartPoint = null;
        _selectedAnnotationIndex = -1;
        _movingAnnotationIndex = -1;
        _moveStartPoint = null;
        _moveBaselineAnnotation = null;
        _moveHistoryCaptured = false;
        _nextNumber = 1;
        DrawingCanvas.ReleaseMouseCapture();
        RedrawAnnotations();
        UpdateActionState();
        SetStatus("Все пометки очищены.");
    }

    private void BtnCopy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetImage(CreateCompositeBitmap());
            SetStatus("Размеченный скриншот скопирован в буфер.");
            _statusSink?.Invoke("Размеченный скриншот скопирован в буфер.");
        }
        catch (Exception ex)
        {
            ObsidianMessageBox.Warn(this, $"Не удалось скопировать изображение.\n{ex.Message}", "Разметка скриншота");
        }
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        SaveCompositeBitmap();
    }

    private void BtnCloseWindow_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void DrawingCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var point = ClampPoint(e.GetPosition(DrawingCanvas));

        switch (_currentTool)
        {
            case AnnotatorTool.Move:
                _selectedAnnotationIndex = FindAnnotationIndexAt(point);
                _movingAnnotationIndex = _selectedAnnotationIndex;
                _moveStartPoint = _movingAnnotationIndex >= 0 ? point : null;
                _moveBaselineAnnotation = _movingAnnotationIndex >= 0
                    ? _annotations[_movingAnnotationIndex]
                    : null;
                _moveHistoryCaptured = false;

                if (_movingAnnotationIndex >= 0)
                {
                    DrawingCanvas.CaptureMouse();
                    SetStatus("Объект выбран. Тяните мышкой, чтобы переместить.");
                }
                else
                {
                    SetStatus("Ничего не выбрано. Кликните по существующей пометке.");
                }

                RedrawAnnotations();
                break;
            case AnnotatorTool.Number:
                AddAnnotation(new NumberAnnotation(point, _nextNumber++, _currentColor, _currentStrokeThickness));
                SetStatus("Номерной маркер добавлен.");
                break;
            case AnnotatorTool.Text:
                var noteText = string.IsNullOrWhiteSpace(TxtNoteContent.Text)
                    ? "Пометка"
                    : TxtNoteContent.Text.Trim();
                AddAnnotation(new TextAnnotation(point, noteText, _currentColor, _currentStrokeThickness));
                SetStatus("Текстовая пометка добавлена.");
                break;
            default:
                _dragStartPoint = point;
                _previewAnnotation = CreateDragAnnotation(point, point);
                DrawingCanvas.CaptureMouse();
                RedrawAnnotations();
                break;
        }

        e.Handled = true;
    }

    private void DrawingCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        var currentPoint = ClampPoint(e.GetPosition(DrawingCanvas));

        if (_movingAnnotationIndex >= 0 && _moveStartPoint is not null && _moveBaselineAnnotation is not null)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            var delta = currentPoint - _moveStartPoint.Value;
            if (!_moveHistoryCaptured && delta.Length > 0.5)
            {
                PushHistory();
                _moveHistoryCaptured = true;
            }

            _annotations[_movingAnnotationIndex] = TranslateAnnotation(_moveBaselineAnnotation, delta);
            RedrawAnnotations();
            return;
        }

        if (_dragStartPoint is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        _previewAnnotation = CreateDragAnnotation(_dragStartPoint.Value, currentPoint);
        RedrawAnnotations();
    }

    private void DrawingCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_movingAnnotationIndex >= 0)
        {
            _selectedAnnotationIndex = _movingAnnotationIndex;
            _movingAnnotationIndex = -1;
            _moveStartPoint = null;
            _moveBaselineAnnotation = null;
            _moveHistoryCaptured = false;
            DrawingCanvas.ReleaseMouseCapture();
            RedrawAnnotations();
            SetStatus("Пометка перемещена.");
            e.Handled = true;
            return;
        }

        if (_dragStartPoint is null)
        {
            return;
        }

        var endPoint = ClampPoint(e.GetPosition(DrawingCanvas));
        var selectionRect = NormalizeRect(_dragStartPoint.Value, endPoint);
        var finalAnnotation = CreateFinalAnnotation(_dragStartPoint.Value, endPoint);

        _dragStartPoint = null;
        _previewAnnotation = null;
        DrawingCanvas.ReleaseMouseCapture();

        if (_currentTool == AnnotatorTool.Crop)
        {
            if (selectionRect.Width >= 12 && selectionRect.Height >= 12)
            {
                ApplyCrop(selectionRect);
            }
            else
            {
                RedrawAnnotations();
            }

            e.Handled = true;
            return;
        }

        if (finalAnnotation is not null)
        {
            AddAnnotation(finalAnnotation);
            SetStatus("Пометка добавлена.");
        }
        else
        {
            RedrawAnnotations();
        }

        e.Handled = true;
    }

    private void DrawingCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_movingAnnotationIndex >= 0)
        {
            if (_moveHistoryCaptured && _history.Count > 0)
            {
                RestoreSnapshot(_history.Pop());
            }

            _movingAnnotationIndex = -1;
            _moveStartPoint = null;
            _moveBaselineAnnotation = null;
            _moveHistoryCaptured = false;
            DrawingCanvas.ReleaseMouseCapture();
            SetStatus("Перемещение отменено.");
            e.Handled = true;
            return;
        }

        if (_dragStartPoint is null && _previewAnnotation is null)
        {
            return;
        }

        _dragStartPoint = null;
        _previewAnnotation = null;
        DrawingCanvas.ReleaseMouseCapture();
        RedrawAnnotations();
        SetStatus("Текущая фигура отменена.");
        e.Handled = true;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.S)
        {
            SaveCompositeBitmap();
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C)
        {
            BtnCopy_Click(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.Z)
        {
            BtnUndo_Click(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.D0)
        {
            SetZoom(1);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Delete && _selectedAnnotationIndex >= 0 && _selectedAnnotationIndex < _annotations.Count)
        {
            PushHistory();
            _annotations.RemoveAt(_selectedAnnotationIndex);
            _selectedAnnotationIndex = -1;
            RecalculateNextNumber();
            RedrawAnnotations();
            UpdateActionState();
            SetStatus("Выбранная пометка удалена.");
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private void AddAnnotation(ScreenshotAnnotation annotation)
    {
        PushHistory();
        _annotations.Add(annotation);
        _selectedAnnotationIndex = _annotations.Count - 1;
        RedrawAnnotations();
        UpdateActionState();
    }

    private void UpdateToolSelectionVisuals()
    {
        foreach (var (button, tool) in _toolButtonMap)
        {
            button.Style = (Style)FindResource(tool == _currentTool
                ? "AnnotatorToolButtonStyleActive"
                : "AnnotatorToolButtonStyle");
        }

        TxtNoteContent.IsEnabled = _currentTool == AnnotatorTool.Text;
        TxtNoteContent.Opacity = _currentTool == AnnotatorTool.Text ? 1 : 0.72;
        TxtToolHint.Text = _currentTool switch
        {
            AnnotatorTool.Move => "Перемещение: кликните по пометке и перетащите её мышкой.",
            AnnotatorTool.Crop => "Область: выделите прямоугольник, и он станет новым скриншотом. Ctrl+Z вернёт прошлый кадр.",
            AnnotatorTool.Line => "Линия: кликните и тяните по скриншоту.",
            AnnotatorTool.Rectangle => "Рамка: кликните и тяните, чтобы выделить область.",
            AnnotatorTool.Number => "Нумерация: просто кликните в нужной точке.",
            AnnotatorTool.Text => "Текст: введите подпись сверху и кликните по скриншоту.",
            _ => "Стрелка: кликните и тяните по скриншоту."
        };
    }

    private void UpdateColorSelectionVisuals()
    {
        foreach (var (button, color) in _colorButtonMap)
        {
            var isSelected = color == _currentColor;
            button.Background = Brushes.Transparent;
            button.BorderBrush = isSelected
                ? new SolidColorBrush(Color.FromRgb(101, 185, 255))
                : new SolidColorBrush(Color.FromRgb(209, 216, 224));
            button.BorderThickness = isSelected
                ? new Thickness(2.5)
                : new Thickness(1.5);
            button.Opacity = isSelected ? 1 : 0.88;
        }
    }

    private void UpdateThicknessSelectionVisuals()
    {
        foreach (var (button, thickness) in _thicknessButtonMap)
        {
            button.Style = (Style)FindResource(Math.Abs(thickness - _currentStrokeThickness) < 0.1
                ? "AnnotatorThicknessButtonStyleActive"
                : "AnnotatorThicknessButtonStyle");
        }
    }

    private void UpdateActionState()
    {
        var hasAnnotations = _annotations.Count > 0;
        BtnUndo.IsEnabled = _history.Count > 0;
        BtnClear.IsEnabled = hasAnnotations;
        TxtMarkerCounter.Text = $"Следующий номер: {_nextNumber}";
    }

    private void RedrawAnnotations()
    {
        DrawingCanvas.Children.Clear();

        for (var index = 0; index < _annotations.Count; index++)
        {
            AddAnnotationVisual(_annotations[index], isPreview: false, isSelected: index == _selectedAnnotationIndex);
        }

        if (_previewAnnotation is not null)
        {
            AddAnnotationVisual(_previewAnnotation, isPreview: true, isSelected: false);
        }
    }

    private void AddAnnotationVisual(ScreenshotAnnotation annotation, bool isPreview, bool isSelected)
    {
        switch (annotation)
        {
            case LineAnnotation line:
                AddLineVisual(line, isPreview);
                break;
            case RectangleAnnotation rectangle:
                AddRectangleVisual(rectangle, isPreview);
                break;
            case NumberAnnotation number:
                AddNumberVisual(number, isPreview);
                break;
            case TextAnnotation text:
                AddTextVisual(text, isPreview);
                break;
        }

        if (!isPreview && isSelected)
        {
            AddSelectionVisual(annotation);
        }
    }

    private void AddLineVisual(LineAnnotation annotation, bool isPreview)
    {
        var strokeBrush = CreateBrush(annotation.Color, isPreview ? 0.76 : 1);
        var line = new Line
        {
            X1 = annotation.Start.X,
            Y1 = annotation.Start.Y,
            X2 = annotation.End.X,
            Y2 = annotation.End.Y,
            Stroke = strokeBrush,
            StrokeThickness = annotation.StrokeThickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };

        if (isPreview)
        {
            line.StrokeDashArray = [6, 4];
        }

        DrawingCanvas.Children.Add(line);

        if (!annotation.IsArrow)
        {
            return;
        }

        foreach (var (start, end) in BuildArrowHead(annotation.Start, annotation.End, annotation.StrokeThickness))
        {
            var arrowLine = new Line
            {
                X1 = start.X,
                Y1 = start.Y,
                X2 = end.X,
                Y2 = end.Y,
                Stroke = strokeBrush,
                StrokeThickness = annotation.StrokeThickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };

            if (isPreview)
            {
                arrowLine.StrokeDashArray = [6, 4];
            }

            DrawingCanvas.Children.Add(arrowLine);
        }
    }

    private void AddRectangleVisual(RectangleAnnotation annotation, bool isPreview)
    {
        var rectangle = new Rectangle
        {
            Width = annotation.Bounds.Width,
            Height = annotation.Bounds.Height,
            Stroke = CreateBrush(annotation.Color, isPreview ? 0.76 : 1),
            StrokeThickness = annotation.StrokeThickness,
            RadiusX = 10,
            RadiusY = 10
        };

        if (isPreview)
        {
            rectangle.StrokeDashArray = [8, 5];
        }

        Canvas.SetLeft(rectangle, annotation.Bounds.Left);
        Canvas.SetTop(rectangle, annotation.Bounds.Top);
        DrawingCanvas.Children.Add(rectangle);
    }

    private void AddNumberVisual(NumberAnnotation annotation, bool isPreview)
    {
        var border = new Border
        {
            Width = NumberBadgeSize,
            Height = NumberBadgeSize,
            CornerRadius = new CornerRadius(NumberBadgeSize / 2),
            Background = new SolidColorBrush(Color.FromArgb(isPreview ? (byte)168 : (byte)220, 11, 18, 27)),
            BorderBrush = CreateBrush(annotation.Color, isPreview ? 0.72 : 1),
            BorderThickness = new Thickness(Math.Max(2, annotation.StrokeThickness - 1))
        };

        border.Child = new TextBlock
        {
            Text = annotation.Number.ToString(CultureInfo.InvariantCulture),
            Foreground = CreateBrush(annotation.Color, isPreview ? 0.82 : 1),
            FontSize = 17,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };

        Canvas.SetLeft(border, annotation.Position.X - (NumberBadgeSize / 2));
        Canvas.SetTop(border, annotation.Position.Y - (NumberBadgeSize / 2));
        DrawingCanvas.Children.Add(border);
    }

    private void AddTextVisual(TextAnnotation annotation, bool isPreview)
    {
        var border = new Border
        {
            MaxWidth = TextMaxWidth,
            Background = new SolidColorBrush(Color.FromArgb(isPreview ? (byte)184 : (byte)224, 12, 18, 28)),
            BorderBrush = CreateBrush(annotation.Color, isPreview ? 0.8 : 1),
            BorderThickness = new Thickness(Math.Max(2, annotation.StrokeThickness)),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(TextPaddingX, TextPaddingY, TextPaddingX, TextPaddingY)
        };

        border.Child = new TextBlock
        {
            Text = annotation.Text,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(243, 246, 252)),
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            MaxWidth = TextMaxWidth - (TextPaddingX * 2)
        };

        Canvas.SetLeft(border, annotation.Position.X);
        Canvas.SetTop(border, annotation.Position.Y);
        DrawingCanvas.Children.Add(border);
    }

    private ScreenshotAnnotation CreateDragAnnotation(Point start, Point end)
    {
        return _currentTool switch
        {
            AnnotatorTool.Line => new LineAnnotation(start, end, _currentColor, _currentStrokeThickness, false),
            AnnotatorTool.Crop => new RectangleAnnotation(NormalizeRect(start, end), _currentColor, _currentStrokeThickness),
            AnnotatorTool.Rectangle => new RectangleAnnotation(NormalizeRect(start, end), _currentColor, _currentStrokeThickness),
            _ => new LineAnnotation(start, end, _currentColor, _currentStrokeThickness, true)
        };
    }

    private ScreenshotAnnotation? CreateFinalAnnotation(Point start, Point end)
    {
        switch (_currentTool)
        {
            case AnnotatorTool.Line:
            case AnnotatorTool.Arrow:
                if ((end - start).Length < 8)
                {
                    return null;
                }

                return new LineAnnotation(start, end, _currentColor, _currentStrokeThickness, _currentTool == AnnotatorTool.Arrow);
            case AnnotatorTool.Rectangle:
                var rect = NormalizeRect(start, end);
                return rect.Width < 10 || rect.Height < 10
                    ? null
                    : new RectangleAnnotation(rect, _currentColor, _currentStrokeThickness);
            case AnnotatorTool.Crop:
                return null;
            default:
                return null;
        }
    }

    private void PushHistory()
    {
        _history.Push(new AnnotatorSnapshot(CloneBitmap(_baseBitmap), [.. _annotations], _nextNumber, _selectedAnnotationIndex));
        UpdateActionState();
    }

    private void RestoreSnapshot(AnnotatorSnapshot snapshot)
    {
        ApplyBaseBitmap(snapshot.Bitmap);
        _annotations.Clear();
        _annotations.AddRange(snapshot.Annotations);
        _nextNumber = snapshot.NextNumber;
        _selectedAnnotationIndex = snapshot.SelectedIndex >= 0 && snapshot.SelectedIndex < _annotations.Count
            ? snapshot.SelectedIndex
            : -1;
        _previewAnnotation = null;
        _dragStartPoint = null;
        _movingAnnotationIndex = -1;
        _moveStartPoint = null;
        _moveBaselineAnnotation = null;
        _moveHistoryCaptured = false;
        DrawingCanvas.ReleaseMouseCapture();
        RedrawAnnotations();
        UpdateActionState();
    }

    private void SetZoom(double zoom)
    {
        _zoom = Math.Clamp(zoom, 0.25, 4);
        ApplyWorkspaceScale();
        UpdateZoomState();
    }

    private void ZoomToFit()
    {
        if (WorkspaceScrollViewer.ViewportWidth <= 0 || WorkspaceScrollViewer.ViewportHeight <= 0)
        {
            return;
        }

        var fitScale = Math.Min(
            WorkspaceScrollViewer.ViewportWidth / Math.Max(1, _baseBitmap.PixelWidth),
            WorkspaceScrollViewer.ViewportHeight / Math.Max(1, _baseBitmap.PixelHeight));

        var normalizedZoom = _baseScale <= 0
            ? fitScale
            : fitScale / _baseScale;

        SetZoom(Math.Min(1, normalizedZoom));
        SetStatus("Скриншот вписан в окно. Для точной работы можно приблизить.");
    }

    private void FitWindowToAvailableBounds()
    {
        WindowBoundsHelper.FitToAvailableBounds(this, margin: 24, owner: Owner);
    }

    private void UpdateZoomState()
    {
        TxtZoomValue.Text = $"{Math.Round(_zoom * 100):0}%";
    }

    private void ApplyWorkspaceScale()
    {
        var effectiveScale = Math.Max(0.05, _baseScale * _zoom);
        _workspaceScale.ScaleX = effectiveScale;
        _workspaceScale.ScaleY = effectiveScale;
    }

    private void ConfigureOverlayMode()
    {
        if (_overlayContext is null)
        {
            return;
        }

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;

        Left = _overlayContext.OverlayBoundsDip.Left;
        Top = _overlayContext.OverlayBoundsDip.Top;
        Width = _overlayContext.OverlayBoundsDip.Width;
        Height = _overlayContext.OverlayBoundsDip.Height;

        ShellFrame.Margin = new Thickness(0);
        ShellFrame.Background = Brushes.Transparent;
        ShellFrame.BorderThickness = new Thickness(0);
        ShellFrame.CornerRadius = new CornerRadius(0);

        StageFrame.Margin = new Thickness(0);
        StageFrame.Background = Brushes.Transparent;
        StageFrame.BorderThickness = new Thickness(0);
        StageFrame.CornerRadius = new CornerRadius(0);

        MonitorBackgroundImage.Source = _overlayContext.BackgroundBitmap;
        MonitorBackgroundImage.Visibility = Visibility.Visible;
        MonitorBackgroundShade.Visibility = Visibility.Visible;
        StageGlowLeft.Visibility = Visibility.Collapsed;
        StageGlowRight.Visibility = Visibility.Collapsed;

        WorkspaceViewport.HorizontalAlignment = HorizontalAlignment.Left;
        WorkspaceViewport.VerticalAlignment = VerticalAlignment.Top;
        WorkspaceViewport.Margin = new Thickness(
            _overlayContext.SelectionBoundsDip.Left,
            _overlayContext.SelectionBoundsDip.Top,
            0,
            0);
        WorkspaceViewport.Width = _overlayContext.SelectionBoundsDip.Width;
        WorkspaceViewport.Height = _overlayContext.SelectionBoundsDip.Height;

        SelectedAreaFrame.Visibility = Visibility.Visible;
        SelectedAreaFrame.HorizontalAlignment = HorizontalAlignment.Left;
        SelectedAreaFrame.VerticalAlignment = VerticalAlignment.Top;
        SelectedAreaFrame.Margin = WorkspaceViewport.Margin;
        SelectedAreaFrame.Width = WorkspaceViewport.Width;
        SelectedAreaFrame.Height = WorkspaceViewport.Height;

        InfoCard.Visibility = Visibility.Collapsed;

        _baseScale = Math.Min(
            _overlayContext.SelectionBoundsDip.Width / Math.Max(1, _baseBitmap.PixelWidth),
            _overlayContext.SelectionBoundsDip.Height / Math.Max(1, _baseBitmap.PixelHeight));
        _baseScale = Math.Max(0.05, _baseScale);
        ApplyWorkspaceScale();

        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(PositionOverlayChrome));
    }

    private void PositionOverlayChrome()
    {
        if (_overlayContext is null)
        {
            return;
        }

        BottomToolbarHost.HorizontalAlignment = HorizontalAlignment.Left;
        BottomToolbarHost.VerticalAlignment = VerticalAlignment.Top;
        BottomToolbarHost.Margin = new Thickness(
            Math.Max(18, _overlayContext.SelectionBoundsDip.Left + ((_overlayContext.SelectionBoundsDip.Width - BottomToolbarHost.ActualWidth) / 2)),
            Math.Min(Height - BottomToolbarHost.ActualHeight - 18, _overlayContext.SelectionBoundsDip.Bottom + 18),
            0,
            0);

        var railLeft = _overlayContext.SelectionBoundsDip.Right + 18;
        if (railLeft + ActionRailHost.ActualWidth > Width - 18)
        {
            railLeft = Math.Max(18, _overlayContext.SelectionBoundsDip.Left - ActionRailHost.ActualWidth - 18);
        }

        ActionRailHost.HorizontalAlignment = HorizontalAlignment.Left;
        ActionRailHost.VerticalAlignment = VerticalAlignment.Top;
        ActionRailHost.Margin = new Thickness(
            railLeft,
            Math.Max(18, _overlayContext.SelectionBoundsDip.Top + ((_overlayContext.SelectionBoundsDip.Height - ActionRailHost.ActualHeight) / 2)),
            0,
            0);

        NoteCard.VerticalAlignment = VerticalAlignment.Top;
        NoteCard.HorizontalAlignment = HorizontalAlignment.Left;
        NoteCard.Margin = new Thickness(
            Math.Max(18, _overlayContext.SelectionBoundsDip.Left),
            Math.Max(18, _overlayContext.SelectionBoundsDip.Top - NoteCard.ActualHeight - 18),
            0,
            0);
    }

    private int FindAnnotationIndexAt(Point point)
    {
        for (var index = _annotations.Count - 1; index >= 0; index--)
        {
            if (IsPointInsideAnnotation(_annotations[index], point))
            {
                return index;
            }
        }

        return -1;
    }

    private bool IsPointInsideAnnotation(ScreenshotAnnotation annotation, Point point)
    {
        switch (annotation)
        {
            case LineAnnotation line:
                var hitRadius = Math.Max(14, line.StrokeThickness + 8);
                return DistanceToSegment(point, line.Start, line.End) <= hitRadius ||
                       (line.IsArrow && BuildArrowHead(line.Start, line.End, line.StrokeThickness)
                           .Any(segment => DistanceToSegment(point, segment.Start, segment.End) <= hitRadius));
            case RectangleAnnotation rectangle:
                var expandedBounds = rectangle.Bounds;
                var inflateBy = Math.Max(14, rectangle.StrokeThickness + 8);
                expandedBounds.Inflate(inflateBy, inflateBy);
                return expandedBounds.Contains(point);
            case NumberAnnotation number:
                return (point - number.Position).Length <= (NumberBadgeSize / 2) + 10 + number.StrokeThickness;
            case TextAnnotation text:
                var textBounds = GetTextBounds(text);
                textBounds.Inflate(10 + text.StrokeThickness, 10 + text.StrokeThickness);
                return textBounds.Contains(point);
            default:
                return false;
        }
    }

    private ScreenshotAnnotation TranslateAnnotation(ScreenshotAnnotation annotation, Vector delta)
    {
        return annotation switch
        {
            LineAnnotation line => line with
            {
                Start = ClampPoint(line.Start + delta),
                End = ClampPoint(line.End + delta)
            },
            RectangleAnnotation rectangle => new RectangleAnnotation(
                ConstrainRect(rectangle.Bounds, delta),
                rectangle.Color,
                rectangle.StrokeThickness),
            NumberAnnotation number => number with
            {
                Position = ClampPoint(number.Position + delta)
            },
            TextAnnotation text => text with
            {
                Position = ClampPoint(text.Position + delta)
            },
            _ => annotation
        };
    }

    private void ApplyCrop(Rect bounds)
    {
        var cropRect = NormalizeRect(bounds.TopLeft, bounds.BottomRight);
        var pixelRect = new Int32Rect(
            (int)Math.Floor(cropRect.X),
            (int)Math.Floor(cropRect.Y),
            Math.Max(1, Math.Min(_baseBitmap.PixelWidth - (int)Math.Floor(cropRect.X), (int)Math.Ceiling(cropRect.Width))),
            Math.Max(1, Math.Min(_baseBitmap.PixelHeight - (int)Math.Floor(cropRect.Y), (int)Math.Ceiling(cropRect.Height))));

        if (pixelRect.Width < 4 || pixelRect.Height < 4)
        {
            SetStatus("Область слишком мала для отдельного скриншота.");
            return;
        }

        PushHistory();

        var translatedAnnotations = _annotations
            .Select(annotation => CropAnnotation(annotation, cropRect))
            .Where(annotation => annotation is not null)
            .Cast<ScreenshotAnnotation>()
            .ToList();

        var cropped = new CroppedBitmap(_baseBitmap, pixelRect);
        ApplyBaseBitmap(cropped);

        _annotations.Clear();
        _annotations.AddRange(translatedAnnotations);
        _selectedAnnotationIndex = -1;
        RecalculateNextNumber();
        RedrawAnnotations();
        UpdateActionState();
        ZoomToFit();
        SetStatus("Выделенная область стала новым скриншотом. Ctrl+Z вернёт предыдущий кадр.");
    }

    private ScreenshotAnnotation? CropAnnotation(ScreenshotAnnotation annotation, Rect cropBounds)
    {
        static Point Translate(Point point, Rect crop) => new(point.X - crop.Left, point.Y - crop.Top);

        return annotation switch
        {
            LineAnnotation line when cropBounds.Contains(line.Start) && cropBounds.Contains(line.End) => new LineAnnotation(
                Translate(line.Start, cropBounds),
                Translate(line.End, cropBounds),
                line.Color,
                line.StrokeThickness,
                line.IsArrow),
            RectangleAnnotation rectangle => CropRectangleAnnotation(rectangle, cropBounds),
            NumberAnnotation number when cropBounds.Contains(number.Position) => number with
            {
                Position = Translate(number.Position, cropBounds)
            },
            TextAnnotation text when cropBounds.Contains(text.Position) => text with
            {
                Position = Translate(text.Position, cropBounds)
            },
            _ => null
        };
    }

    private ScreenshotAnnotation? CropRectangleAnnotation(RectangleAnnotation annotation, Rect cropBounds)
    {
        var clipped = Rect.Intersect(annotation.Bounds, cropBounds);
        if (clipped.IsEmpty || clipped.Width < 8 || clipped.Height < 8)
        {
            return null;
        }

        return new RectangleAnnotation(
            new Rect(
                clipped.Left - cropBounds.Left,
                clipped.Top - cropBounds.Top,
                clipped.Width,
                clipped.Height),
            annotation.Color,
            annotation.StrokeThickness);
    }

    private Rect ConstrainRect(Rect rect, Vector delta)
    {
        var translated = new Rect(rect.Location + delta, rect.Size);

        if (translated.Left < 0)
        {
            translated.X = 0;
        }

        if (translated.Top < 0)
        {
            translated.Y = 0;
        }

        if (translated.Right > DrawingCanvas.Width)
        {
            translated.X = DrawingCanvas.Width - translated.Width;
        }

        if (translated.Bottom > DrawingCanvas.Height)
        {
            translated.Y = DrawingCanvas.Height - translated.Height;
        }

        return translated;
    }

    private void AddSelectionVisual(ScreenshotAnnotation annotation)
    {
        var bounds = GetAnnotationBounds(annotation);
        bounds.Inflate(Math.Max(8, annotation.StrokeThickness + 3), Math.Max(8, annotation.StrokeThickness + 3));

        var rectangle = new Rectangle
        {
            Width = Math.Max(8, bounds.Width),
            Height = Math.Max(8, bounds.Height),
            Stroke = new SolidColorBrush(Color.FromArgb(190, 241, 246, 252)),
            StrokeThickness = 1.5,
            RadiusX = 10,
            RadiusY = 10,
            StrokeDashArray = [5, 4]
        };

        Canvas.SetLeft(rectangle, bounds.Left);
        Canvas.SetTop(rectangle, bounds.Top);
        DrawingCanvas.Children.Add(rectangle);
    }

    private Rect GetAnnotationBounds(ScreenshotAnnotation annotation)
    {
        return annotation switch
        {
            LineAnnotation line => NormalizeRect(line.Start, line.End),
            RectangleAnnotation rectangle => rectangle.Bounds,
            NumberAnnotation number => new Rect(
                number.Position.X - (NumberBadgeSize / 2),
                number.Position.Y - (NumberBadgeSize / 2),
                NumberBadgeSize,
                NumberBadgeSize),
            TextAnnotation text => GetTextBounds(text),
            _ => Rect.Empty
        };
    }

    private Rect GetTextBounds(TextAnnotation annotation)
    {
        var formattedText = CreateFormattedText(
            annotation.Text,
            new SolidColorBrush(Color.FromRgb(243, 246, 252)),
            16,
            FontWeights.SemiBold);
        formattedText.MaxTextWidth = TextMaxWidth - (TextPaddingX * 2);

        return new Rect(
            annotation.Position.X,
            annotation.Position.Y,
            formattedText.Width + (TextPaddingX * 2),
            formattedText.Height + (TextPaddingY * 2));
    }

    private static double DistanceToSegment(Point point, Point start, Point end)
    {
        var segment = end - start;
        if (segment.LengthSquared < double.Epsilon)
        {
            return (point - start).Length;
        }

        var projection = Vector.Multiply(point - start, segment) / segment.LengthSquared;
        projection = Math.Clamp(projection, 0, 1);
        var closest = start + (segment * projection);
        return (point - closest).Length;
    }

    private BitmapSource CreateCompositeBitmap()
    {
        var dpiX = _baseBitmap.DpiX > 0 ? _baseBitmap.DpiX : 96;
        var dpiY = _baseBitmap.DpiY > 0 ? _baseBitmap.DpiY : 96;
        var exportComment = GetExportCommentText();
        var exportCommentHeight = string.IsNullOrWhiteSpace(exportComment)
            ? 0
            : MeasureExportCommentHeight(exportComment, _baseBitmap.PixelWidth);

        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(_baseBitmap, new Rect(0, 0, _baseBitmap.PixelWidth, _baseBitmap.PixelHeight));

            foreach (var annotation in _annotations)
            {
                DrawAnnotation(context, annotation);
            }

            if (exportCommentHeight > 0)
            {
                DrawExportComment(
                    context,
                    exportComment!,
                    new Rect(0, _baseBitmap.PixelHeight, _baseBitmap.PixelWidth, exportCommentHeight));
            }
        }

        var bitmap = new RenderTargetBitmap(
            _baseBitmap.PixelWidth,
            _baseBitmap.PixelHeight + exportCommentHeight,
            dpiX,
            dpiY,
            PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private void DrawAnnotation(DrawingContext context, ScreenshotAnnotation annotation)
    {
        switch (annotation)
        {
            case LineAnnotation line:
                DrawLineAnnotation(context, line);
                break;
            case RectangleAnnotation rectangle:
                DrawRectangleAnnotation(context, rectangle);
                break;
            case NumberAnnotation number:
                DrawNumberAnnotation(context, number);
                break;
            case TextAnnotation text:
                DrawTextAnnotation(context, text);
                break;
        }
    }

    private void DrawLineAnnotation(DrawingContext context, LineAnnotation annotation)
    {
        var pen = new Pen(CreateBrush(annotation.Color), annotation.StrokeThickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };

        context.DrawLine(pen, annotation.Start, annotation.End);

        if (!annotation.IsArrow)
        {
            return;
        }

        foreach (var (start, end) in BuildArrowHead(annotation.Start, annotation.End, annotation.StrokeThickness))
        {
            context.DrawLine(pen, start, end);
        }
    }

    private void DrawRectangleAnnotation(DrawingContext context, RectangleAnnotation annotation)
    {
        var pen = new Pen(CreateBrush(annotation.Color), annotation.StrokeThickness)
        {
            LineJoin = PenLineJoin.Round
        };

        context.DrawRoundedRectangle(null, pen, annotation.Bounds, 10, 10);
    }

    private void DrawNumberAnnotation(DrawingContext context, NumberAnnotation annotation)
    {
        var center = annotation.Position;
        var radius = NumberBadgeSize / 2;
        var fillBrush = new SolidColorBrush(Color.FromArgb(220, 11, 18, 27));
        fillBrush.Freeze();
        var pen = new Pen(CreateBrush(annotation.Color), Math.Max(2, annotation.StrokeThickness - 1))
        {
            LineJoin = PenLineJoin.Round
        };

        context.DrawEllipse(fillBrush, pen, center, radius, radius);

        var formattedText = CreateFormattedText(
            annotation.Number.ToString(CultureInfo.InvariantCulture),
            CreateBrush(annotation.Color),
            18,
            FontWeights.Bold);

        context.DrawText(
            formattedText,
            new Point(center.X - (formattedText.Width / 2), center.Y - (formattedText.Height / 2)));
    }

    private void DrawTextAnnotation(DrawingContext context, TextAnnotation annotation)
    {
        var formattedText = CreateFormattedText(
            annotation.Text,
            new SolidColorBrush(Color.FromRgb(243, 246, 252)),
            16,
            FontWeights.SemiBold);
        formattedText.MaxTextWidth = TextMaxWidth - (TextPaddingX * 2);

        var width = formattedText.Width + (TextPaddingX * 2);
        var height = formattedText.Height + (TextPaddingY * 2);
        var rect = new Rect(annotation.Position.X, annotation.Position.Y, width, height);

        var fillBrush = new SolidColorBrush(Color.FromArgb(224, 12, 18, 28));
        fillBrush.Freeze();
        var pen = new Pen(CreateBrush(annotation.Color), Math.Max(2, annotation.StrokeThickness))
        {
            LineJoin = PenLineJoin.Round
        };

        context.DrawRoundedRectangle(fillBrush, pen, rect, 10, 10);
        context.DrawText(formattedText, new Point(rect.Left + TextPaddingX, rect.Top + TextPaddingY));
    }

    private FormattedText CreateFormattedText(string text, Brush brush, double fontSize, FontWeight fontWeight)
    {
        return new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, fontWeight, FontStretches.Normal),
            fontSize,
            brush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
    }

    private void SaveCompositeBitmap()
    {
        try
        {
            Directory.CreateDirectory(_screenshotFolder);
            var path = IOPath.Combine(
                _screenshotFolder,
                $"{_filePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}_annotated.png");

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(CreateCompositeBitmap()));

            using var stream = File.Create(path);
            encoder.Save(stream);

            SetStatus($"Скриншот сохранён: {IOPath.GetFileName(path)}");
            _statusSink?.Invoke($"Скриншот сохранён: {IOPath.GetFileName(path)}");
        }
        catch (Exception ex)
        {
            ObsidianMessageBox.Warn(this, $"Не удалось сохранить размеченный скриншот.\n{ex.Message}", "Разметка скриншота");
        }
    }

    private string? GetExportCommentText()
    {
        if (ChkIncludeCommentInExport?.IsChecked != true)
        {
            return null;
        }

        var text = TxtCodexComment?.Text?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private int MeasureExportCommentHeight(string comment, int imageWidth)
    {
        var title = CreateFormattedText(
            "Комментарий для Codex",
            new SolidColorBrush(Color.FromRgb(243, 246, 252)),
            20,
            FontWeights.Bold);

        var body = CreateFormattedText(
            comment,
            new SolidColorBrush(Color.FromRgb(206, 216, 232)),
            17,
            FontWeights.Normal);
        body.MaxTextWidth = Math.Max(320, imageWidth - 56);

        var height = 24 + title.Height + 12 + body.Height + 24;
        return (int)Math.Ceiling(height);
    }

    private void DrawExportComment(DrawingContext context, string comment, Rect bounds)
    {
        var backgroundBrush = new SolidColorBrush(Color.FromRgb(10, 17, 25));
        backgroundBrush.Freeze();
        var borderBrush = new SolidColorBrush(Color.FromRgb(31, 43, 58));
        borderBrush.Freeze();

        context.DrawRectangle(backgroundBrush, null, bounds);
        context.DrawLine(new Pen(borderBrush, 1), new Point(bounds.Left, bounds.Top), new Point(bounds.Right, bounds.Top));

        var title = CreateFormattedText(
            "Комментарий для Codex",
            new SolidColorBrush(Color.FromRgb(243, 246, 252)),
            20,
            FontWeights.Bold);
        context.DrawText(title, new Point(bounds.Left + 24, bounds.Top + 18));

        var body = CreateFormattedText(
            comment,
            new SolidColorBrush(Color.FromRgb(206, 216, 232)),
            17,
            FontWeights.Normal);
        body.MaxTextWidth = Math.Max(320, bounds.Width - 48);
        context.DrawText(body, new Point(bounds.Left + 24, bounds.Top + 18 + title.Height + 12));
    }

    private void SetStatus(string message)
    {
        TxtStatus.Text = message;
    }

    private void RecalculateNextNumber()
    {
        _nextNumber = _annotations
            .OfType<NumberAnnotation>()
            .Select(annotation => annotation.Number)
            .DefaultIfEmpty(0)
            .Max() + 1;
    }

    private static Rect NormalizeRect(Point start, Point end)
    {
        var left = Math.Min(start.X, end.X);
        var top = Math.Min(start.Y, end.Y);
        var width = Math.Abs(end.X - start.X);
        var height = Math.Abs(end.Y - start.Y);

        return new Rect(left, top, width, height);
    }

    private Point ClampPoint(Point point)
    {
        return new Point(
            Math.Clamp(point.X, 0, DrawingCanvas.Width),
            Math.Clamp(point.Y, 0, DrawingCanvas.Height));
    }

    private static Brush CreateBrush(Color color, double opacity = 1)
    {
        var brush = new SolidColorBrush(Color.FromArgb(
            (byte)Math.Round(255 * opacity),
            color.R,
            color.G,
            color.B));
        brush.Freeze();
        return brush;
    }

    private static IEnumerable<(Point Start, Point End)> BuildArrowHead(Point start, Point end, double strokeThickness)
    {
        var direction = start - end;
        if (direction.Length < double.Epsilon)
        {
            yield break;
        }

        direction.Normalize();
        var angle = Math.Atan2(direction.Y, direction.X);
        var headLength = Math.Max(ArrowHeadLength, strokeThickness * 4);

        var leftPoint = new Point(
            end.X + (headLength * Math.Cos(angle - ArrowHeadAngle)),
            end.Y + (headLength * Math.Sin(angle - ArrowHeadAngle)));
        var rightPoint = new Point(
            end.X + (headLength * Math.Cos(angle + ArrowHeadAngle)),
            end.Y + (headLength * Math.Sin(angle + ArrowHeadAngle)));

        yield return (end, leftPoint);
        yield return (end, rightPoint);
    }

    private enum AnnotatorTool
    {
        Move,
        Crop,
        Arrow,
        Line,
        Rectangle,
        Number,
        Text
    }

    private abstract record ScreenshotAnnotation(Color Color, double StrokeThickness);

    private sealed record LineAnnotation(Point Start, Point End, Color Color, double StrokeThickness, bool IsArrow) : ScreenshotAnnotation(Color, StrokeThickness);

    private sealed record RectangleAnnotation(Rect Bounds, Color Color, double StrokeThickness) : ScreenshotAnnotation(Color, StrokeThickness);

    private sealed record NumberAnnotation(Point Position, int Number, Color Color, double StrokeThickness) : ScreenshotAnnotation(Color, StrokeThickness);

    private sealed record TextAnnotation(Point Position, string Text, Color Color, double StrokeThickness) : ScreenshotAnnotation(Color, StrokeThickness);

    private sealed record AnnotatorSnapshot(
        BitmapSource Bitmap,
        List<ScreenshotAnnotation> Annotations,
        int NextNumber,
        int SelectedIndex);
}

public sealed record ScreenshotAnnotatorOverlayContext(
    BitmapSource BackgroundBitmap,
    Rect OverlayBoundsDip,
    Rect SelectionBoundsDip);
