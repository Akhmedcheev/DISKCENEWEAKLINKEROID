using System.Windows;
using WeakestLink.Views;

namespace WeakestLink.Tests;

public sealed class MonitorLayoutHelperTests
{
    [Fact]
    public void FindSecondaryWorkArea_ReturnsMonitorThatDoesNotContainOperatorCenter()
    {
        var operatorArea = new Rect(0, 0, 1920, 1080);
        var monitors = new[]
        {
            new Rect(0, 0, 1920, 1080),
            new Rect(1920, 0, 1920, 1080)
        };

        var result = MonitorLayoutHelper.FindSecondaryWorkArea(operatorArea, monitors);

        Assert.Equal(monitors[1], result);
    }

    [Fact]
    public void FindSecondaryWorkArea_ReturnsNull_WhenOnlyOperatorMonitorExists()
    {
        var operatorArea = new Rect(0, 0, 1920, 1080);
        var monitors = new[]
        {
            new Rect(0, 0, 1920, 1080)
        };

        var result = MonitorLayoutHelper.FindSecondaryWorkArea(operatorArea, monitors);

        Assert.Null(result);
    }

    [Fact]
    public void CreatePreviewBounds_StaysInsideOperatorWorkArea()
    {
        var operatorArea = new Rect(0, 0, 1920, 1080);

        var preview = MonitorLayoutHelper.CreatePreviewBounds(operatorArea);

        Assert.True(preview.Left >= operatorArea.Left);
        Assert.True(preview.Top >= operatorArea.Top);
        Assert.True(preview.Right <= operatorArea.Right);
        Assert.True(preview.Bottom <= operatorArea.Bottom);
        Assert.True(preview.Width >= 420);
        Assert.True(preview.Height >= 680);
    }
}
