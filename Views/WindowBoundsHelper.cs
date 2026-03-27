using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace WeakestLink.Views;

internal static class WindowBoundsHelper
{
    private const uint MonitorDefaultToNearest = 2;

    internal static Rect GetAvailableBounds(Window window, Window? owner = null, double margin = 0)
    {
        var referenceWindow = owner is { IsLoaded: true } ? owner : window;
        var bounds = TryGetMonitorWorkArea(referenceWindow)
            ?? TryGetMonitorWorkArea(window)
            ?? new Rect(
                SystemParameters.WorkArea.Left,
                SystemParameters.WorkArea.Top,
                SystemParameters.WorkArea.Width,
                SystemParameters.WorkArea.Height);

        return new Rect(
            bounds.Left + margin,
            bounds.Top + margin,
            Math.Max(0, bounds.Width - (margin * 2)),
            Math.Max(0, bounds.Height - (margin * 2)));
    }

    internal static Rect GetMonitorBounds(Window window, Window? owner = null, double margin = 0)
    {
        var referenceWindow = owner is { IsLoaded: true } ? owner : window;
        var bounds = TryGetMonitorBounds(referenceWindow)
            ?? TryGetMonitorBounds(window)
            ?? new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);

        return new Rect(
            bounds.Left + margin,
            bounds.Top + margin,
            Math.Max(0, bounds.Width - (margin * 2)),
            Math.Max(0, bounds.Height - (margin * 2)));
    }

    internal static void FitToAvailableBounds(Window window, double margin = 24, Window? owner = null, bool preservePosition = false)
    {
        var bounds = GetAvailableBounds(window, owner, margin);

        var minWidth = ResolveFiniteSize(window.MinWidth);
        var minHeight = ResolveFiniteSize(window.MinHeight);
        var width = ResolveFiniteSize(window.Width, minWidth > 0 ? minWidth : 0);
        var height = ResolveFiniteSize(window.Height, minHeight > 0 ? minHeight : 0);

        if (width <= 0)
        {
            width = Math.Max(minWidth, Math.Min(bounds.Width, window.ActualWidth > 0 ? window.ActualWidth : bounds.Width));
        }

        if (height <= 0)
        {
            height = Math.Max(minHeight, Math.Min(bounds.Height, window.ActualHeight > 0 ? window.ActualHeight : bounds.Height));
        }

        window.MaxWidth = Math.Max(minWidth, bounds.Width);
        window.MaxHeight = Math.Max(minHeight, bounds.Height);

        window.Width = Math.Min(width, window.MaxWidth);
        window.Height = Math.Min(height, window.MaxHeight);

        if (preservePosition && IsFiniteCoordinate(window.Left) && IsFiniteCoordinate(window.Top))
        {
            window.Left = Math.Min(Math.Max(window.Left, bounds.Left), Math.Max(bounds.Left, bounds.Right - window.Width));
            window.Top = Math.Min(Math.Max(window.Top, bounds.Top), Math.Max(bounds.Top, bounds.Bottom - window.Height));
            return;
        }

        window.Left = bounds.Left + Math.Max(0, (bounds.Width - window.Width) / 2);
        window.Top = bounds.Top + Math.Max(0, (bounds.Height - window.Height) / 2);
    }

    internal static void FitToMonitorBounds(Window window, double margin = 0, Window? owner = null, bool preservePosition = false)
    {
        var bounds = GetMonitorBounds(window, owner, margin);

        var minWidth = ResolveFiniteSize(window.MinWidth);
        var minHeight = ResolveFiniteSize(window.MinHeight);

        window.MaxWidth = Math.Max(minWidth, bounds.Width);
        window.MaxHeight = Math.Max(minHeight, bounds.Height);
        window.Width = Math.Max(minWidth, bounds.Width);
        window.Height = Math.Max(minHeight, bounds.Height);

        if (preservePosition && IsFiniteCoordinate(window.Left) && IsFiniteCoordinate(window.Top))
        {
            window.Left = Math.Min(Math.Max(window.Left, bounds.Left), Math.Max(bounds.Left, bounds.Right - window.Width));
            window.Top = Math.Min(Math.Max(window.Top, bounds.Top), Math.Max(bounds.Top, bounds.Bottom - window.Height));
            return;
        }

        window.Left = bounds.Left;
        window.Top = bounds.Top;
    }

    private static Rect? TryGetMonitorWorkArea(Window window)
    {
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                return null;
            }

            var monitor = MonitorFromWindow(handle, MonitorDefaultToNearest);
            if (monitor == IntPtr.Zero)
            {
                return null;
            }

            var monitorInfo = new MonitorInfo();
            monitorInfo.Size = Marshal.SizeOf<MonitorInfo>();

            if (!GetMonitorInfo(monitor, ref monitorInfo))
            {
                return null;
            }

            var source = PresentationSource.FromVisual(window);
            var fromDevice = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
            var topLeft = fromDevice.Transform(new Point(monitorInfo.WorkArea.Left, monitorInfo.WorkArea.Top));
            var bottomRight = fromDevice.Transform(new Point(monitorInfo.WorkArea.Right, monitorInfo.WorkArea.Bottom));
            return new Rect(topLeft, bottomRight);
        }
        catch
        {
            return null;
        }
    }

    private static Rect? TryGetMonitorBounds(Window window)
    {
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                return null;
            }

            var monitor = MonitorFromWindow(handle, MonitorDefaultToNearest);
            if (monitor == IntPtr.Zero)
            {
                return null;
            }

            var monitorInfo = new MonitorInfo();
            monitorInfo.Size = Marshal.SizeOf<MonitorInfo>();

            if (!GetMonitorInfo(monitor, ref monitorInfo))
            {
                return null;
            }

            var source = PresentationSource.FromVisual(window);
            var fromDevice = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
            var topLeft = fromDevice.Transform(new Point(monitorInfo.MonitorArea.Left, monitorInfo.MonitorArea.Top));
            var bottomRight = fromDevice.Transform(new Point(monitorInfo.MonitorArea.Right, monitorInfo.MonitorArea.Bottom));
            return new Rect(topLeft, bottomRight);
        }
        catch
        {
            return null;
        }
    }

    private static double ResolveFiniteSize(double value, double fallback = 0)
        => double.IsNaN(value) || double.IsInfinity(value) ? fallback : value;

    private static bool IsFiniteCoordinate(double value)
        => !(double.IsNaN(value) || double.IsInfinity(value));

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct RectNative
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public RectNative MonitorArea;
        public RectNative WorkArea;
        public uint Flags;
    }
}
