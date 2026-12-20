namespace CreatorPulse.Desktop.Tests;

public class PanelLayoutTests
{
    private static readonly Placement Primary = new(1, new(0, 0, 1920, 1040));
    private static readonly Placement Left = new(2, new(-1600, -180, 1600, 980));

    [Fact]
    public void FirstLaunchAndResetCenterThePanel()
    {
        var placed = PanelLayout.Fit(null, Primary, false, 1);
        Assert.Equal(new Bounds(675, 341, 570, 358), placed);
    }

    [Fact]
    public void RestoresNegativeCoordinatesOnTheSameMonitor()
    {
        var saved = new Placement(2, new(-1100, -150, 630, 390));
        Assert.Equal(saved.Bounds, PanelLayout.Fit(saved, Left, false, 1));
    }

    [Fact]
    public void MissingMonitorCentersOnPrimaryAndPreservesSize()
    {
        var saved = new Placement(2, new(-1100, -150, 630, 390));
        Assert.Equal(new Bounds(645, 325, 630, 390), PanelLayout.Fit(saved, Primary, false, 1));
    }

    [Fact]
    public void ClampsToWorkAreaAfterATaskbarOrResolutionChange()
    {
        var saved = new Placement(1, new(1490, 930, 600, 360));
        var area = new Placement(1, new(48, 40, 1232, 680));
        Assert.Equal(new Bounds(680, 360, 600, 360), PanelLayout.Fit(saved, area, false, 1));
    }

    [Fact]
    public void HandlesAWorkAreaSmallerThanTheNormalMinimum()
    {
        var small = new Placement(1, new(10, 20, 390, 290));
        var oversized = new Placement(1, new(int.MaxValue, int.MinValue, int.MaxValue, int.MaxValue));
        Assert.Equal(small.Bounds, PanelLayout.Fit(oversized, small, false, 1.5));
    }

    [Theory]
    [InlineData(true, 318)]
    [InlineData(false, 501)]
    public void RespectsScaledMinimums(bool compact, int height)
    {
        var saved = new Placement(1, new(-300, -10, 50, 80));
        Assert.Equal(new Bounds(0, 0, 645, height), PanelLayout.Fit(saved, Primary, compact, 1.5));
    }

    [Fact]
    public void CompactSwitchKeepsTheTopLeftCornerIfThereIsSpace()
    {
        var saved = new Placement(1, new(145, 270, 560, PanelLayout.DefaultHeight(true, 1)));
        Assert.Equal(new Bounds(145, 270, 560, 224), PanelLayout.Fit(saved, Primary, true, 1));
    }

    [Theory]
    [InlineData(1.00, 640, 405, 224)]
    [InlineData(1.25, 800, 506, 280)]
    [InlineData(1.50, 960, 608, 336)]
    [InlineData(2.00, 1280, 810, 448)]
    public void MonitorFallbackPreservesPhysicalPanelSizes(double scale, int width, int expandedHeight, int compactHeight)
    {
        var resized = new Bounds(-50000, 0, PanelLayout.Pixels(640, scale), PanelLayout.Pixels(405, scale));
        var saved = new Placement(2, resized with { Height = PanelLayout.DefaultHeight(true, scale) });

        var compact = PanelLayout.Fit(saved, Primary, true, scale);
        Assert.Equal(width, compact.Width);
        Assert.Equal(compactHeight, compact.Height);

        var restored = new Placement(Primary.DisplayId, compact with { Height = resized.Height });
        var expanded = PanelLayout.Fit(restored, Primary, false, scale);
        Assert.Equal(width, expanded.Width);
        Assert.Equal(expandedHeight, expanded.Height);
    }
}
