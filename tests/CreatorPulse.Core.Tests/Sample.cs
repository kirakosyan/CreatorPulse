namespace CreatorPulse.Core.Tests;

internal static class Sample
{
    public static string Json { get; } = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", "channel.json"));
    public static ChannelReport Report { get; } = ChannelReport.Parse(Json);
}

internal sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}
