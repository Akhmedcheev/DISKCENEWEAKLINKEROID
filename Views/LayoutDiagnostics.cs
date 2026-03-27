using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WeakestLink.Views;

/// <summary>
/// Walks the visual tree and detects clipped, overflowed, or zero-sized visible elements.
/// Call <see cref="RunDiagnostics"/> on any window to get a report.
/// </summary>
public static class LayoutDiagnostics
{
    public sealed record Issue(string Path, string ElementType, string Problem, Rect Bounds, Size Desired);

    public static List<Issue> RunDiagnostics(Window window)
    {
        window.UpdateLayout();
        var issues = new List<Issue>();
        Walk(window, window, issues, "Window");
        return issues;
    }

    public static string FormatReport(List<Issue> issues)
    {
        if (issues.Count == 0)
            return "Layout diagnostics: no issues found.";

        var sb = new StringBuilder();
        sb.AppendLine($"Layout diagnostics: {issues.Count} issue(s) found");
        sb.AppendLine(new string('─', 70));

        foreach (var g in issues.GroupBy(i => i.Problem.Split(':')[0]))
        {
            sb.AppendLine($"\n■ {g.Key} ({g.Count()}):");
            foreach (var issue in g)
            {
                sb.AppendLine($"  {issue.ElementType} @ {issue.Path}");
                sb.AppendLine($"    {issue.Problem}");
                sb.AppendLine($"    Actual: {issue.Bounds.Width:F0}×{issue.Bounds.Height:F0}  Desired: {issue.Desired.Width:F0}×{issue.Desired.Height:F0}");
            }
        }

        return sb.ToString();
    }

    private static void Walk(DependencyObject element, Window root, List<Issue> issues, string path)
    {
        if (element is FrameworkElement fe)
        {
            Analyze(fe, root, issues, path);
        }

        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(element, i);
            var childName = (child as FrameworkElement)?.Name;
            var childType = child.GetType().Name;
            var childPath = string.IsNullOrEmpty(childName)
                ? $"{path}/{childType}[{i}]"
                : $"{path}/{childType}#{childName}";

            Walk(child, root, issues, childPath);
        }
    }

    private static void Analyze(FrameworkElement fe, Window root, List<Issue> issues, string path)
    {
        // Skip collapsed/hidden elements — they're intentionally invisible
        if (fe.Visibility != Visibility.Visible)
            return;

        var actual = new Size(fe.ActualWidth, fe.ActualHeight);
        var desired = fe.DesiredSize;
        var typeName = fe.GetType().Name;

        // 1. Zero-sized visible element (except layout containers which can be empty)
        if (actual.Width < 1 && actual.Height < 1 && !IsLayoutContainer(fe))
        {
            issues.Add(new Issue(path, typeName,
                "ZERO SIZE: visible element has 0×0 actual size",
                new Rect(0, 0, 0, 0), desired));
            return; // no point checking further
        }

        // 2. Desired > Actual (element wanted more space than it got = clipped)
        const double tolerance = 2.0; // ignore sub-pixel differences
        if (desired.Width > actual.Width + tolerance || desired.Height > actual.Height + tolerance)
        {
            var clipW = Math.Max(0, desired.Width - actual.Width);
            var clipH = Math.Max(0, desired.Height - actual.Height);

            // Only report significant clipping (>20px)
            if (clipW > 20 || clipH > 20)
            {
                issues.Add(new Issue(path, typeName,
                    $"CLIPPED: desired {desired.Width:F0}×{desired.Height:F0} but got {actual.Width:F0}×{actual.Height:F0} (cut {clipW:F0}×{clipH:F0})",
                    new Rect(0, 0, actual.Width, actual.Height), desired));
            }
        }

        // 3. Element extends beyond parent bounds
        if (fe.Parent is FrameworkElement parent && parent.ActualWidth > 0 && parent.ActualHeight > 0)
        {
            try
            {
                var transform = fe.TransformToAncestor(parent);
                var topLeft = transform.Transform(new Point(0, 0));
                var bottomRight = new Point(topLeft.X + actual.Width, topLeft.Y + actual.Height);

                var overflowRight = bottomRight.X - parent.ActualWidth;
                var overflowBottom = bottomRight.Y - parent.ActualHeight;

                if (overflowRight > 5 || overflowBottom > 5)
                {
                    issues.Add(new Issue(path, typeName,
                        $"OVERFLOW: extends {Math.Max(0, overflowRight):F0}px right, {Math.Max(0, overflowBottom):F0}px bottom past parent {parent.GetType().Name}",
                        new Rect(topLeft.X, topLeft.Y, actual.Width, actual.Height), desired));
                }
            }
            catch
            {
                // Transform can fail if not in same visual tree
            }
        }

        // 4. Trimmed text
        if (fe is TextBlock tb && tb.TextTrimming != TextTrimming.None)
        {
            // Check if text is actually trimmed using FormattedText measurement
            try
            {
                var typeface = new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch);
                var formatted = new FormattedText(
                    tb.Text ?? "",
                    System.Globalization.CultureInfo.CurrentCulture,
                    tb.FlowDirection,
                    typeface,
                    tb.FontSize,
                    tb.Foreground,
                    VisualTreeHelper.GetDpi(tb).PixelsPerDip);

                if (formatted.Width > actual.Width + 2)
                {
                    issues.Add(new Issue(path, typeName,
                        $"TRIMMED TEXT: \"{Truncate(tb.Text, 40)}\" needs {formatted.Width:F0}px but has {actual.Width:F0}px",
                        new Rect(0, 0, actual.Width, actual.Height),
                        new Size(formatted.Width, formatted.Height)));
                }
            }
            catch
            {
                // Ignore measurement failures
            }
        }

        // 5. Button/control with content cut off
        if (fe is ContentControl cc && cc.Content is string text && actual.Width > 0)
        {
            try
            {
                var typeface = new Typeface(cc.FontFamily, cc.FontStyle, cc.FontWeight, cc.FontStretch);
                var formatted = new FormattedText(
                    text,
                    System.Globalization.CultureInfo.CurrentCulture,
                    cc.FlowDirection,
                    typeface,
                    cc.FontSize,
                    cc.Foreground,
                    VisualTreeHelper.GetDpi(cc).PixelsPerDip);

                var padding = cc.Padding;
                var neededWidth = formatted.Width + padding.Left + padding.Right + 4;

                if (neededWidth > actual.Width + 5)
                {
                    issues.Add(new Issue(path, typeName,
                        $"BUTTON TEXT CUT: \"{Truncate(text, 30)}\" needs {neededWidth:F0}px but button is {actual.Width:F0}px",
                        new Rect(0, 0, actual.Width, actual.Height),
                        new Size(neededWidth, actual.Height)));
                }
            }
            catch { }
        }

        // 6. Element extends beyond window bounds
        try
        {
            var toWindow = fe.TransformToAncestor(root);
            var pos = toWindow.Transform(new Point(0, 0));

            if (pos.Y + actual.Height > root.ActualHeight + 5)
            {
                var overflow = pos.Y + actual.Height - root.ActualHeight;
                issues.Add(new Issue(path, typeName,
                    $"OFF-SCREEN: bottom edge {overflow:F0}px below window (pos Y={pos.Y:F0}, height={actual.Height:F0}, window={root.ActualHeight:F0})",
                    new Rect(pos.X, pos.Y, actual.Width, actual.Height), desired));
            }

            if (pos.X + actual.Width > root.ActualWidth + 5)
            {
                var overflow = pos.X + actual.Width - root.ActualWidth;
                issues.Add(new Issue(path, typeName,
                    $"OFF-SCREEN: right edge {overflow:F0}px past window (pos X={pos.X:F0}, width={actual.Width:F0}, window={root.ActualWidth:F0})",
                    new Rect(pos.X, pos.Y, actual.Width, actual.Height), desired));
            }
        }
        catch { }
    }

    private static bool IsLayoutContainer(FrameworkElement fe)
        => fe is Panel or Grid or StackPanel or DockPanel or WrapPanel
           or Border or Decorator or ContentPresenter or ItemsPresenter;

    private static string Truncate(string? s, int maxLen)
        => s is null ? "" : s.Length <= maxLen ? s : s[..maxLen] + "…";
}
