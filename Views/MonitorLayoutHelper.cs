using System.Windows;

namespace WeakestLink.Views;

public static class MonitorLayoutHelper
{
    public static Rect? FindSecondaryWorkArea(Rect operatorWorkArea, IReadOnlyList<Rect> monitorWorkAreas)
    {
        var operatorCenter = new Point(
            operatorWorkArea.Left + (operatorWorkArea.Width / 2),
            operatorWorkArea.Top + (operatorWorkArea.Height / 2));

        foreach (var workArea in monitorWorkAreas)
        {
            if (workArea.Width <= 0 || workArea.Height <= 0)
            {
                continue;
            }

            if (!ContainsPoint(workArea, operatorCenter))
            {
                return workArea;
            }
        }

        return null;
    }

    public static Rect CreatePreviewBounds(Rect operatorBounds, double desiredWidth = 540, double desiredHeight = 860)
    {
        var width = Math.Min(desiredWidth, Math.Max(420, operatorBounds.Width * 0.42));
        var height = Math.Min(desiredHeight, Math.Max(680, operatorBounds.Height - 80));
        var left = Math.Max(operatorBounds.Left + 24, operatorBounds.Right - width - 24);
        var top = operatorBounds.Top + Math.Max(24, (operatorBounds.Height - height) / 2);

        return new Rect(left, top, width, height);
    }

    private static bool ContainsPoint(Rect rect, Point point)
    {
        return point.X >= rect.Left &&
               point.X < rect.Right &&
               point.Y >= rect.Top &&
               point.Y < rect.Bottom;
    }
}
