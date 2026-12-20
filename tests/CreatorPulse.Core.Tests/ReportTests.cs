using System.Text.Json.Nodes;

namespace CreatorPulse.Core.Tests;

public class ReportTests
{
    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void RejectsMalformedOrMissingReports(string json)
    {
        Assert.Throws<InvalidDataException>(() => ChannelReport.Parse(json));
    }

    [Theory]
    [InlineData("schemaVersion", "2")]
    [InlineData("channelName", "null")]
    [InlineData("channelId", "\" \"")]
    [InlineData("subscriberCount", "-1")]
    [InlineData("reportedThrough", "\"2026-02-30\"")]
    [InlineData("syncedAtUtc", "\"2026-12-18T13:00:00+02:00\"")]
    [InlineData("lifetimeStart", "\"2027-01-01\"")]
    [InlineData("periods", "null")]
    [InlineData("periods", "[]")]
    [InlineData("periods", "[null]")]
    public void IdentifiesInvalidFields(string field, string value)
    {
        var root = JsonNode.Parse(Sample.Json)!.AsObject();
        root[field] = JsonNode.Parse(value);

        var error = Assert.Throws<InvalidDataException>(() => ChannelReport.Parse(root.ToJsonString()));
        Assert.Contains(field, error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("""[{"days":7},{"days":7}]""", "Duplicate period")]
    [InlineData("""[{"days":null},{"days":null}]""", "Duplicate period")]
    [InlineData("""[{"days":0}]""", "Unsupported period")]
    [InlineData("""[{"days":30}]""", "Unsupported period")]
    [InlineData("""[{"days":null,"previous":{"views":5}}]""", "lifetime")]
    [InlineData("""[{"views":99}]""", "days")]
    [InlineData("""[{"days":7,"days":28}]""", "days")]
    [InlineData("""[{"days":7,"subscribersLost":-1}]""", "Negative")]
    [InlineData("""[{"days":7,"previous":{"views":-1}}]""", "Negative")]
    [InlineData("""[{"days":7,"leaders":{"hours":{"views":12}}}]""", "views")]
    public void RejectsInconsistentPeriods(string periods, string message)
    {
        var root = JsonNode.Parse(Sample.Json)!.AsObject();
        root["periods"] = JsonNode.Parse(periods);

        var error = Assert.Throws<InvalidDataException>(() => ChannelReport.Parse(root.ToJsonString()));
        Assert.Contains(message, error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RejectsAWiderComparisonThanTheReportingHistory()
    {
        var root = JsonNode.Parse(Sample.Json)!.AsObject();
        root["lifetimeStart"] = "2026-12-11";
        root["periods"] = JsonNode.Parse("""[{"days":7,"views":14,"previous":{"views":10}}]""");

        var error = Assert.Throws<InvalidDataException>(() => ChannelReport.Parse(root.ToJsonString()));
        Assert.Contains("lifetimeStart", error.Message);
    }

    [Fact]
    public void ExplicitNullAndMissingMetricsStayDistinctFromMeasuredZeros()
    {
        var root = JsonNode.Parse(Sample.Json)!.AsObject();
        root["subscriberCount"] = null;
        root["periods"] = JsonNode.Parse("""[{"days":7,"views":0,"previous":{"views":null}}]""");
        var report = ChannelReport.Parse(root.ToJsonString());

        Assert.Null(report.SubscriberCount);
        var period = Assert.Single(report.Periods);
        Assert.Equal(0, period.Views);
        Assert.Null(period.EstimatedMinutesWatched);
        Assert.Null(period.Previous!.Views);
        Assert.Null(period.Leaders);
    }
}
