using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WeakestLink.Views;

[SupportedOSPlatform("windows")]
internal static class WindowScreenshotHelper
{
    private const int DwmaExtendedFrameBounds = 9;
    private const uint MonitorDefaultToNearest = 2;

    public static BitmapSource Capture(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Окно ещё не создано.");
        }

        var bounds = GetCaptureBounds(handle);
        return CaptureBounds(bounds);
    }

    public static BitmapSource CaptureMonitor(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Окно ещё не создано.");
        }

        return CaptureBounds(GetMonitorBounds(handle));
    }

    public static Rect GetCaptureBoundsDip(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Окно ещё не создано.");
        }

        var bounds = GetCaptureBounds(handle);
        var source = PresentationSource.FromVisual(window);
        var transform = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;

        var topLeft = transform.Transform(new System.Windows.Point(bounds.Left, bounds.Top));
        var bottomRight = transform.Transform(new System.Windows.Point(bounds.Right, bounds.Bottom));

        return new Rect(topLeft, bottomRight);
    }

    public static BitmapSource CaptureArea(Window window, Rect selectionBounds)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Окно ещё не создано.");
        }

        var bounds = GetCaptureBounds(handle);
        var sourceWidth = Math.Max(1, window.ActualWidth);
        var sourceHeight = Math.Max(1, window.ActualHeight);

        var scaleX = bounds.Width / sourceWidth;
        var scaleY = bounds.Height / sourceHeight;

        var left = bounds.Left + (int)Math.Floor(Math.Max(0, selectionBounds.Left) * scaleX);
        var top = bounds.Top + (int)Math.Floor(Math.Max(0, selectionBounds.Top) * scaleY);
        var width = Math.Max(1, (int)Math.Ceiling(selectionBounds.Width * scaleX));
        var height = Math.Max(1, (int)Math.Ceiling(selectionBounds.Height * scaleY));

        var clamped = new RectInt
        {
            Left = Math.Clamp(left, bounds.Left, bounds.Right - 1),
            Top = Math.Clamp(top, bounds.Top, bounds.Bottom - 1),
            Right = Math.Clamp(left + width, bounds.Left + 1, bounds.Right),
            Bottom = Math.Clamp(top + height, bounds.Top + 1, bounds.Bottom)
        };

        return CaptureBounds(clamped);
    }

    private static BitmapSource CaptureBounds(RectInt bounds)
    {
        var width = Math.Max(1, bounds.Width);
        var height = Math.Max(1, bounds.Height);

        using var bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(
                bounds.Left,
                bounds.Top,
                0,
                0,
                new System.Drawing.Size(width, height),
                CopyPixelOperation.SourceCopy);
        }

        return CreateBitmapSource(bitmap);
    }

    private static BitmapSource CreateBitmapSource(Bitmap bitmap)
    {
        var hBitmap = bitmap.GetHbitmap();
        try
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            DeleteObject(hBitmap);
        }
    }

    private static RectInt GetCaptureBounds(IntPtr handle)
    {
        if (DwmGetWindowAttribute(
                handle,
                DwmaExtendedFrameBounds,
                out var frameBounds,
                Marshal.SizeOf<RectInt>()) == 0 &&
            frameBounds.Width > 0 &&
            frameBounds.Height > 0)
        {
            return frameBounds;
        }

        if (!GetWindowRect(handle, out var windowRect))
        {
            throw new InvalidOperationException("Не удалось получить границы окна.");
        }

        return windowRect;
    }

    private static RectInt GetMonitorBounds(IntPtr handle)
    {
        var monitor = MonitorFromWindow(handle, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
        {
            throw new InvalidOperationException("Не удалось определить монитор окна.");
        }

        var monitorInfo = new MonitorInfo
        {
            Size = Marshal.SizeOf<MonitorInfo>()
        };

        if (!GetMonitorInfo(monitor, ref monitorInfo))
        {
            throw new InvalidOperationException("Не удалось получить границы монитора.");
        }

        return monitorInfo.MonitorArea;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(
        IntPtr hwnd,
        int dwAttribute,
        out RectInt pvAttribute,
        int cbAttribute);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out RectInt lpRect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential)]
    private struct RectInt
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width => Right - Left;

        public int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public RectInt MonitorArea;
        public RectInt WorkArea;
        public uint Flags;
    }
}
