namespace CreatorPulse.Core;

public enum Metric { Subscribers, Views, Hours }

public sealed record ReportWindow(DateOnly Start, DateOnly End);

/// <summary>Value is expressed in the selected metric, including hours for watch time.</summary>
public sealed record LeadingVideo(string Title, decimal Value);

public sealed record ChannelSnapshot(
    string ChannelId,
    string ChannelName,
    bool IsSample,
    DateTimeOffset SyncedAtUtc,
    TimeSpan SyncAge,
    int? Days,
    ReportWindow Window,
    ReportWindow? PreviousWindow,
    long? SubscriberCount,
    long? NetSubscribers,
    long? Views,
    decimal? ViewsChangePercent,
    decimal? WatchHours,
    decimal? HoursChangePercent,
    Metric SelectedMetric,
    LeadingVideo? Leader);

public sealed class SnapshotBuilder(TimeProvider clock)
{
    public ChannelSnapshot Build(ChannelReport report, int? days, Metric metric)
    {
        var period = report.Periods.SingleOrDefault(p => p.Days == days)
            ?? throw new ArgumentException($"No report for period {days?.ToString() ?? "lifetime"}.", nameof(days));

        // Only sync age follows the clock. DateOnly arithmetic keeps reporting days intact across DST.
        var age = clock.GetUtcNow() - report.SyncedAtUtc;
        var end = report.ReportedThrough;
        var start = days is int length ? end.AddDays(1 - length) : report.LifetimeStart;
        var comparison = days is int n && period.Previous is not null
            ? new ReportWindow(start.AddDays(-n), start.AddDays(-1))
            : null;

        return new ChannelSnapshot(
            ChannelId: report.ChannelId,
            ChannelName: report.ChannelName,
            IsSample: report.IsSample,
            SyncedAtUtc: report.SyncedAtUtc,
            SyncAge: age < TimeSpan.Zero ? TimeSpan.Zero : age,
            Days: days,
            Window: new ReportWindow(start, end),
            PreviousWindow: comparison,
            SubscriberCount: report.SubscriberCount,
            NetSubscribers: days is null ? null : period.SubscribersGained - period.SubscribersLost,
            Views: period.Views,
            ViewsChangePercent: ChangePercent(period.Views, period.Previous?.Views),
            WatchHours: Hours(period.EstimatedMinutesWatched),
            HoursChangePercent: ChangePercent(period.EstimatedMinutesWatched, period.Previous?.EstimatedMinutesWatched),
            SelectedMetric: metric,
            Leader: SelectLeader(period.Leaders, metric));
    }

    private static decimal? Hours(long? minutes) => minutes / 60m;

    private static decimal? ChangePercent(long? current, long? previous) =>
        current.HasValue && previous > 0
            ? (current.Value - previous.Value) * 100m / previous.Value
            : null;

    private static LeadingVideo? SelectLeader(VideoLeaders? leaders, Metric metric)
    {
        (string? title, decimal? value) = metric switch
        {
            Metric.Subscribers => (leaders?.Subscribers?.Title, leaders?.Subscribers?.SubscribersGained),
            Metric.Views => (leaders?.Views?.Title, leaders?.Views?.Views),
            Metric.Hours => (leaders?.Hours?.Title, Hours(leaders?.Hours?.EstimatedMinutesWatched)),
            _ => throw new ArgumentOutOfRangeException(nameof(metric))
        };

        return !string.IsNullOrWhiteSpace(title) && value.HasValue
            ? new LeadingVideo(title, value.Value)
            : null;
    }
}
