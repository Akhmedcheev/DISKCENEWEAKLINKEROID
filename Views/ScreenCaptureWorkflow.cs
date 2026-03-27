using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

namespace WeakestLink.Views;

internal enum ScreenshotCaptureMode
{
    FullScreen,
    Region
}

[SupportedOSPlatform("windows")]
internal static class ScreenCaptureWorkflow
{
    public static bool TryOpenAnnotator(
        Window owner,
        ScreenshotCaptureMode captureMode,
        string screenshotFolder,
        string filePrefix,
        Action<string>? statusSink = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(screenshotFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePrefix);

        owner.UpdateLayout();
        owner.Dispatcher.Invoke(() => { }, DispatcherPriority.Render);

        var monitorBounds = WindowBoundsHelper.GetMonitorBounds(owner);
        var monitorBitmap = WindowScreenshotHelper.CaptureMonitor(owner);

        BitmapSource? selectedBitmap = monitorBitmap;
        ScreenshotAnnotatorOverlayContext? overlayContext = null;

        if (captureMode == ScreenshotCaptureMode.Region)
        {
            var selection = RegionCaptureOverlayWindow.SelectArea(owner, monitorBounds, monitorBitmap);
            if (selection is null)
            {
                return false;
            }

            selectedBitmap = selection.Bitmap;
            overlayContext = new ScreenshotAnnotatorOverlayContext(
                monitorBitmap,
                monitorBounds,
                selection.SelectionBoundsDip);
        }

        if (selectedBitmap is null)
        {
            return false;
        }

        var editor = new ScreenshotAnnotatorWindow(
            selectedBitmap,
            screenshotFolder,
            filePrefix,
            statusSink,
            overlayContext)
        {
            Owner = owner
        };

        editor.Show();
        statusSink?.Invoke(captureMode == ScreenshotCaptureMode.Region
            ? "Снимок области открыт в редакторе разметки."
            : "Снимок экрана открыт в редакторе разметки.");
        return true;
    }
}
