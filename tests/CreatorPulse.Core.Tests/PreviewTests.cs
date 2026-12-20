using System.Globalization;
using CreatorPulse.Preview;

namespace CreatorPulse.Core.Tests;

public class PreviewTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    [Fact]
    public void DefaultsTo28DaysAndHours()
    {
        var result = Run();

        Assert.StartsWith("CreatorPulse · Sample data", result);
        Assert.Contains("Midnight Reads · 28 days", result);
        Assert.Contains("11/20/2026 through 12/17/2026 (Pacific)", result);
        Assert.Contains("Compared with 10/23/2026 – 11/19/2026", result);
        Assert.Contains("8,420  (+346 net)", result);
        Assert.Contains("36,814  (+12.6%)", result);
        Assert.Contains("9,684  (+18.2%)", result);
        Assert.Contains("The Last Signal · 3,416 h", result);
        Assert.Equal(result, Run("--period", "28", "--metric", "hours"));
    }

    [Fact]
    public void LifetimeOmitsComparisons()
    {
        var result = Run("--metric", "views", "--period", "lifetime");

        Assert.Contains("Lifetime", result);
        Assert.Contains("806,245", result);
        Assert.Contains("176,950", result);
        Assert.Contains("The Last Signal · 180,418 views", result);
        Assert.DoesNotContain("Compared with", result);
        Assert.DoesNotContain(" net", result);
        Assert.DoesNotContain("%", result);
    }

    [Fact]
    public void RanksByGrossSubscriberGainsWhileShowingNetGrowth()
    {
        var result = Run("--period", "7", "--metric", "subscribers");

        Assert.Contains("Most subscribers gained", result);
        Assert.Contains("The Last Signal · 46 gained", result);
        Assert.Contains("+81 net", result);
        Assert.Contains("−3.2%", result);
    }

    [Theory]
    [InlineData("--period")]
    [InlineData("--metric")]
    [InlineData("--period 30")]
    [InlineData("--metric minutes")]
    [InlineData("--metric 0")]
    [InlineData("--period 28 --period 7")]
    [InlineData("--metric views --metric hours")]
    [InlineData("--unknown flag")]
    [InlineData("--metric hours extra")]
    public void InvalidOptionsPrintUsageAndFail(string options)
    {
        using var output = new StringWriter(English);
        using var error = new StringWriter(English);

        Assert.NotEqual(0, PreviewApp.Run(options.Split(' '), output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("Usage:", error.ToString());
        Assert.Contains("--period", error.ToString());
        Assert.Contains("--metric", error.ToString());
    }

    [Fact]
    public void ShowsUnavailableValuesAndFormatsMeasuredZeros()
    {
        var period = new PeriodReport(7, Views: 0, SubscribersGained: 0, SubscribersLost: 2,
            Previous: new(12), Leaders: new(Views: new(" ", 0)));
        var report = Sample.Report with { SubscriberCount = null, Periods = [period] };
        var snapshot = new SnapshotBuilder(new TestClock(report.SyncedAtUtc)).Build(report, 7, Metric.Views);
        using var output = new StringWriter(English);

        PreviewText.Write(output, snapshot);

        var text = output.ToString();
        Assert.Contains("—  (−2 net)", text);
        Assert.Contains("0  (−100.0%)", text);
        Assert.Contains("—  (—)", text);
        Assert.Contains("Unavailable", text);
        Assert.Contains("— means", text);
    }

    [Fact]
    public void UsesTheOutputCultureForFractionsAndPercentages()
    {
        var period = new PeriodReport(7, EstimatedMinutesWatched: 92, Previous: new(0, 80),
            Leaders: new(Hours: new("Clip", 30)));
        var report = Sample.Report with { Periods = [period] };
        var snapshot = new SnapshotBuilder(new TestClock(report.SyncedAtUtc)).Build(report, 7, Metric.Hours);
        using var output = new StringWriter(CultureInfo.GetCultureInfo("nb-NO"));

        PreviewText.Write(output, snapshot);

        Assert.Contains("1,5  (+15,0", output.ToString());
        Assert.Contains("Clip · 0,5 h", output.ToString());
    }

    private static string Run(params string[] args)
    {
        using var output = new StringWriter(English);
        using var error = new StringWriter(English);
        var exitCode = PreviewApp.Run(args, output, error);
        Assert.True(exitCode == 0, error.ToString());
        Assert.Empty(error.ToString());
        return output.ToString();
    }
}
