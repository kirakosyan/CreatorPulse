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
        foreach (var metric in Enum.GetValues<Metric>())
        {
            var text = MetricText.For(snapshot, metric, culture);
            var subscribers = metric == Metric.Subscribers;
            var label = subscribers ? "Subscribers now" : text.Label;
            hasMissingData |= text.Value is null || (snapshot.Days.HasValue && text.Change is null);
            var comparison = snapshot.Days is null ? "" : $"  ({text.Change ?? "—"}{(subscribers ? " net" : "")})";
            output.WriteLine($"{label,-17}{text.Value ?? "—"}{comparison}");
        }

        var leader = LeaderText.For(snapshot, culture);
        output.WriteLine();
        output.WriteLine($"{leader.Label}   {leader.Title}{(leader.Value is null ? "" : $" · {leader.Value}")}");
        if (hasMissingData)
            output.WriteLine("— means data is unavailable or the comparison baseline is zero.");
        output.WriteLine("Last synced   {0:g} (local)", snapshot.SyncedAtUtc.ToLocalTime());
    }
}
