using CreatorPulse.Core;

namespace CreatorPulse.Preview;

internal static class PreviewText
{
    public static void Write(TextWriter output, ChannelSnapshot snapshot)
    {
        var culture = output.FormatProvider;
        var period = snapshot.Days is int days ? $"{days} days" : "Lifetime";
        output.WriteLine("CreatorPulse · Sample data");
        output.WriteLine($"{snapshot.ChannelName} · {period}");
        output.WriteLine("{0:d} through {1:d} (Pacific)", snapshot.Window.Start, snapshot.Window.End);
        if (snapshot.PreviousWindow is { } previous)
            output.WriteLine("Compared with {0:d} – {1:d}", previous.Start, previous.End);

        var hasMissingData = false;
        output.WriteLine();
        WriteRow("Subscribers now", snapshot.SubscriberCount?.ToString("N0", culture),
            snapshot.NetSubscribers?.ToString("+#,##0;−#,##0;0", culture), " net");
        WriteRow("Views", snapshot.Views?.ToString("N0", culture), Percent(snapshot.ViewsChangePercent, culture));
        WriteRow("Watch hours", snapshot.WatchHours?.ToString("#,##0.#", culture), Percent(snapshot.HoursChangePercent, culture));

        var (label, unit) = snapshot.SelectedMetric switch
        {
            Metric.Subscribers => ("Most subscribers gained", "gained"),
            Metric.Views => ("Most views", "views"),
            Metric.Hours => ("Most watch hours", "h"),
            _ => throw new ArgumentOutOfRangeException(nameof(snapshot))
        };
        var leader = snapshot.Leader is { } top
            ? $"{top.Title} · {top.Value.ToString("#,##0.#", culture)} {unit}"
            : "Unavailable";

        output.WriteLine();
        output.WriteLine($"{label}   {leader}");
        if (hasMissingData)
            output.WriteLine("— means data is unavailable or the comparison baseline is zero.");
        output.WriteLine("Last synced   {0:g} (local)", snapshot.SyncedAtUtc.ToLocalTime());

        void WriteRow(string name, string? value, string? change, string suffix = "")
        {
            hasMissingData |= value is null || (snapshot.Days.HasValue && change is null);
            var comparison = snapshot.Days is null ? "" : $"  ({change ?? "—"}{suffix})";
            output.WriteLine($"{name,-17}{value ?? "—"}{comparison}");
        }
    }

    private static string? Percent(decimal? value, IFormatProvider culture)
    {
        if (value is null)
            return null;

        var rounded = decimal.Round(value.Value, 1, MidpointRounding.AwayFromZero);
        var sign = rounded switch { > 0 => "+", < 0 => "−", _ => "" };
        return sign + (Math.Abs(rounded) / 100m).ToString("P1", culture);
    }
}
