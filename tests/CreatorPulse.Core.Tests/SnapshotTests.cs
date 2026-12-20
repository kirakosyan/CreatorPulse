namespace CreatorPulse.Core.Tests;

public class SnapshotTests
{
    private readonly SnapshotBuilder builder = new(new TestClock(Sample.Report.SyncedAtUtc));

    [Theory]
    [InlineData(7, Metric.Subscribers, "The Last Signal", 46)]
    [InlineData(7, Metric.Views, "White Horizon", 3508)]
    [InlineData(7, Metric.Hours, "White Horizon", 984)]
    [InlineData(28, Metric.Subscribers, "White Horizon", 142)]
    [InlineData(28, Metric.Views, "Driftwood", 12860)]
    [InlineData(28, Metric.Hours, "The Last Signal", 3416)]
    [InlineData(90, Metric.Subscribers, "Driftwood", 288)]
    [InlineData(90, Metric.Views, "Driftwood", 28118)]
    [InlineData(90, Metric.Hours, "West of Dawn", 7924)]
    [InlineData(null, Metric.Subscribers, "West of Dawn", 1742)]
    [InlineData(null, Metric.Views, "The Last Signal", 180418)]
    [InlineData(null, Metric.Hours, "Driftwood", 42750)]
    public void ChangingMetricOnlyChangesTheLeader(int? days, Metric metric, string title, int value)
    {
        var baseline = builder.Build(Sample.Report, days, Metric.Hours);
        var actual = builder.Build(Sample.Report, days, metric);

        Assert.True(actual.IsSample);
        Assert.Equal("demo-midnight-reads", actual.ChannelId);
        Assert.Equal(8420, actual.SubscriberCount);
        Assert.Equal(baseline with { SelectedMetric = metric, Leader = new LeadingVideo(title, value) }, actual);
    }

    public static TheoryData<int, long, decimal, long, decimal, decimal> RollingPeriods => new()
    {
        { 7, 9318, 2817m, 81, -3.2m, 7.1m },
        { 28, 36814, 9684m, 346, 12.6m, 18.2m },
        { 90, 102745, 25360m, 917, 21.4m, 9.8m }
    };

    [Theory]
    [MemberData(nameof(RollingPeriods))]
    public void RollingTotalsMatchTheSample(int days, long views, decimal hours, long net, decimal viewChange, decimal hourChange)
    {
        var result = builder.Build(Sample.Report, days, Metric.Views);

        Assert.Equal(views, result.Views);
        Assert.Equal(hours, result.WatchHours);
        Assert.Equal(net, result.NetSubscribers);
        Assert.Equal(viewChange, decimal.Round(result.ViewsChangePercent!.Value, 1));
        Assert.Equal(hourChange, decimal.Round(result.HoursChangePercent!.Value, 1));
        Assert.Equal(new DateOnly(2026, 12, 17), result.Window.End);
        Assert.Equal(days, result.Window.End.DayNumber - result.Window.Start.DayNumber + 1);
        Assert.Equal(result.Window.Start.AddDays(-days), result.PreviousWindow!.Start);
        Assert.Equal(result.Window.Start.AddDays(-1), result.PreviousWindow.End);
    }

    [Fact]
    public void LifetimeHasNoComparisonOrNetGrowth()
    {
        var result = builder.Build(Sample.Report, null, Metric.Subscribers);

        Assert.Equal(new ReportWindow(new(2024, 1, 1), new(2026, 12, 17)), result.Window);
        Assert.Equal(806245, result.Views);
        Assert.Equal(176950m, result.WatchHours);
        Assert.Null(result.PreviousWindow);
        Assert.Null(result.ViewsChangePercent);
        Assert.Null(result.HoursChangePercent);
        Assert.Null(result.NetSubscribers);
    }

    [Fact]
    public void ZeroCurrentAndZeroBaselineMeanDifferentThings()
    {
        var period = new PeriodReport(7, Views: 0, EstimatedMinutesWatched: 30,
            SubscribersGained: 2, SubscribersLost: 9, Previous: new(12, 0));
        var snapshot = builder.Build(Sample.Report with { Periods = [period] }, 7, Metric.Views);

        Assert.Equal(0, snapshot.Views);
        Assert.Equal(-100m, snapshot.ViewsChangePercent);
        Assert.Equal(0.5m, snapshot.WatchHours);
        Assert.Null(snapshot.HoursChangePercent);
        Assert.Equal(-7, snapshot.NetSubscribers);
    }

    [Fact]
    public void UsesRawMinutesBeforeDisplayRounding()
    {
        var period = new PeriodReport(28, EstimatedMinutesWatched: 61, Previous: new(0, 60),
            Leaders: new(Hours: new("Short clip", 1)));
        var snapshot = builder.Build(Sample.Report with { Periods = [period] }, 28, Metric.Hours);

        Assert.Equal(61m / 60, snapshot.WatchHours);
        Assert.Equal(100m / 60, snapshot.HoursChangePercent);
        Assert.Equal(new LeadingVideo("Short clip", 1m / 60), snapshot.Leader);
    }

    [Fact]
    public void MissingDataIsNeitherZeroNorBorrowedFromOtherPeriods()
    {
        var period = new PeriodReport(7, Views: 4, SubscribersGained: 5, Leaders: new(Views: new("Other", 3)));
        var report = Sample.Report with
        {
            SubscriberCount = null,
            Periods = [period, Sample.Report.Periods.Single(p => p.Days == 28)]
        };
        var result = builder.Build(report, 7, Metric.Hours);

        Assert.Null(result.SubscriberCount);
        Assert.Null(result.NetSubscribers);
        Assert.Null(result.WatchHours);
        Assert.Null(result.HoursChangePercent);
        Assert.Null(result.ViewsChangePercent);
        Assert.Null(result.Leader);
        Assert.Equal(4, result.Views);
        Assert.Throws<ArgumentException>(() => builder.Build(report, 90, Metric.Views));
    }

    public static TheoryData<DateOnly, DateOnly, DateOnly> PacificTransitions => new()
    {
        { new(2026, 3, 10), new(2026, 3, 4), new(2026, 2, 25) },
        { new(2026, 11, 3), new(2026, 10, 28), new(2026, 10, 21) }
    };

    [Theory]
    [MemberData(nameof(PacificTransitions))]
    public void SevenCalendarDaysSpanPacificClockChanges(DateOnly end, DateOnly start, DateOnly previousStart)
    {
        var report = Sample.Report with { ReportedThrough = end };
        var result = builder.Build(report, 7, Metric.Views);

        Assert.Equal(new ReportWindow(start, end), result.Window);
        Assert.Equal(new ReportWindow(previousStart, start.AddDays(-1)), result.PreviousWindow);
    }

    [Fact]
    public void AdvancingPastMidnightChangesOnlySyncAge()
    {
        var clock = new TestClock(new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero));
        var snapshots = new SnapshotBuilder(clock);
        var before = snapshots.Build(Sample.Report, 28, Metric.Views);
        clock.Now = clock.Now.AddMinutes(2);
        var after = snapshots.Build(Sample.Report, 28, Metric.Views);

        Assert.Equal(new ReportWindow(new(2026, 11, 20), new(2026, 12, 17)), before.Window);
        Assert.Equal(new ReportWindow(new(2026, 10, 23), new(2026, 11, 19)), before.PreviousWindow);
        Assert.Equal(new TimeSpan(14, 44, 0), before.SyncAge);
        Assert.Equal(before with { SyncAge = new TimeSpan(14, 46, 0) }, after);
    }
}
