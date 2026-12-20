using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CreatorPulse.Core;

/// <summary>Normalized channel data. Report dates are Pacific calendar days.</summary>
public sealed record ChannelReport(
    int SchemaVersion,
    bool IsSample,
    string ChannelId,
    string ChannelName,
    DateTimeOffset SyncedAtUtc,
    DateOnly ReportedThrough,
    DateOnly LifetimeStart,
    ImmutableArray<PeriodReport> Periods,
    long? SubscriberCount = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static ChannelReport Parse(string json)
    {
        ChannelReport report;
        try
        {
            report = JsonSerializer.Deserialize<ChannelReport>(json, JsonOptions)
                ?? throw new InvalidDataException("Expected a channel report.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid channel report at {ex.Path ?? "$"}. {ex.Message}", ex);
        }

        report.Validate();
        return report;
    }

    private void Validate()
    {
        if (SchemaVersion != 1)
            throw new InvalidDataException($"Unsupported schemaVersion {SchemaVersion}. Expected 1.");
        if (string.IsNullOrWhiteSpace(ChannelId) || string.IsNullOrWhiteSpace(ChannelName))
            throw new InvalidDataException("channelId and channelName must have a value.");
        if (SyncedAtUtc.Offset != TimeSpan.Zero)
            throw new InvalidDataException("syncedAtUtc must be in UTC.");
        if (LifetimeStart > ReportedThrough)
            throw new InvalidDataException("lifetimeStart cannot follow reportedThrough.");
        if (SubscriberCount < 0)
            throw new InvalidDataException("subscriberCount cannot be negative.");
        if (Periods.IsDefaultOrEmpty)
            throw new InvalidDataException("Expected at least one entry in periods.");

        var seen = new HashSet<int?>();
        for (var i = 0; i < Periods.Length; i++)
        {
            var period = Periods[i] ?? throw new InvalidDataException($"periods[{i}] cannot be null.");
            if (!seen.Add(period.Days))
                throw new InvalidDataException($"Duplicate period for {period.Days?.ToString() ?? "lifetime"} at periods[{i}].");

            period.Validate(LifetimeStart, ReportedThrough);
        }
    }
}

/// <summary>Days is required. Only an explicit JSON null denotes lifetime.</summary>
public sealed record PeriodReport(
    int? Days,
    long? Views = null,
    long? EstimatedMinutesWatched = null,
    long? SubscribersGained = null,
    long? SubscribersLost = null,
    PreviousPeriod? Previous = null,
    VideoLeaders? Leaders = null)
{
    internal void Validate(DateOnly lifetimeStart, DateOnly reportedThrough)
    {
        if (Days is not (7 or 28 or 90 or null))
            throw new InvalidDataException($"Unsupported period of {Days} days. Expected 7, 28, 90 or null.");
        if (Days is null && Previous is not null)
            throw new InvalidDataException("A lifetime report cannot have a previous period.");
        if (Days is int days)
        {
            var requiredDays = Previous is null ? days : 2 * days;
            if (reportedThrough.DayNumber - lifetimeStart.DayNumber + 1 < requiredDays)
                throw new InvalidDataException($"The {days}-day report or its comparison begins before lifetimeStart.");
        }

        if (Views < 0 || EstimatedMinutesWatched < 0 || SubscribersGained < 0 || SubscribersLost < 0 ||
            Previous?.Views < 0 || Previous?.EstimatedMinutesWatched < 0 ||
            Leaders?.Views?.Views < 0 || Leaders?.Hours?.EstimatedMinutesWatched < 0 ||
            Leaders?.Subscribers?.SubscribersGained < 0)
        {
            throw new InvalidDataException($"Negative count in period {Days?.ToString() ?? "lifetime"}.");
        }
    }
}

public sealed record PreviousPeriod(long? Views = null, long? EstimatedMinutesWatched = null);

public sealed record VideoLeaders(
    SubscriberLeader? Subscribers = null,
    ViewLeader? Views = null,
    WatchLeader? Hours = null);

public sealed record SubscriberLeader(string? Title = null, long? SubscribersGained = null);
public sealed record ViewLeader(string? Title = null, long? Views = null);
public sealed record WatchLeader(string? Title = null, long? EstimatedMinutesWatched = null);
