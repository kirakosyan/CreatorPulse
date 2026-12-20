namespace CreatorPulse.Core;

/// <summary>Localizes the snapshot at display time, preserving unavailable values.</summary>
public sealed record MetricText(string Label, string? Value, string? Change, bool IsLoss)
{
    public static MetricText For(ChannelSnapshot snapshot, Metric metric, IFormatProvider culture) => metric switch
    {
        Metric.Subscribers => new("Subscribers", snapshot.SubscriberCount?.ToString("N0", culture),
            snapshot.NetSubscribers?.ToString("+#,##0;−#,##0;0", culture), snapshot.NetSubscribers < 0),
        Metric.Views => new("Views", snapshot.Views?.ToString("N0", culture),
            Percent(snapshot.ViewsChangePercent, culture), snapshot.ViewsChangePercent < 0),
        Metric.Hours => new("Watch hours", snapshot.WatchHours?.ToString("#,##0.#", culture),
            Percent(snapshot.HoursChangePercent, culture), snapshot.HoursChangePercent < 0),
        _ => throw new ArgumentOutOfRangeException(nameof(metric))
    };

    private static string? Percent(decimal? value, IFormatProvider culture)
    {
        if (value is null)
            return null;

        var rounded = decimal.Round(value.Value, 1, MidpointRounding.AwayFromZero);
        var sign = rounded switch { > 0 => "+", < 0 => "−", _ => "" };
        return sign + (Math.Abs(rounded) / 100m).ToString("P1", culture);
    }
}

public sealed record LeaderText(string Label, string Title, string? Value)
{
    public static LeaderText For(ChannelSnapshot snapshot, IFormatProvider culture)
    {
        var (label, unit) = snapshot.SelectedMetric switch
        {
            Metric.Subscribers => ("Most subscribers gained", "gained"),
            Metric.Views => ("Most views", "views"),
            Metric.Hours => ("Most watch hours", "h"),
            _ => throw new ArgumentOutOfRangeException(nameof(snapshot))
        };
        return snapshot.Leader is { } leader
            ? new(label, leader.Title, $"{leader.Value.ToString("#,##0.#", culture)} {unit}")
            : new(label, "Unavailable", null);
    }
}
