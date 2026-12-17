using System.Globalization;
using System.Text.RegularExpressions;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <param name="Every">An interval such as 30m, 6h or 1d, or "off".</param>
public sealed record ScheduleSource(string SourceId, string Every);

/// <summary>fonti schedule: sets how often a source runs (L2-018).</summary>
public sealed partial class ScheduleSourceHandler(ISourceStore sources)
{
    public const string Off = "off";

    public async Task<Source> HandleAsync(ScheduleSource command, CancellationToken cancellationToken)
    {
        var every = Interval(command.Every);
        if (every < Source.ShortestInterval)
        {
            throw new InvalidInputException("The interval must be at least 15 minutes.");
        }

        return await sources.ChangeAsync(command.SourceId, source => source.Schedule(every), cancellationToken)
            ?? throw new SourceNotFoundException();
    }

    /// <summary>An interval in minutes, hours or days, or null for "off".</summary>
    public static TimeSpan? Interval(string text)
    {
        if (string.Equals(text.Trim(), Off, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (Pattern().Match(text.Trim()) is not { Success: true } match
            || !int.TryParse(match.Groups["count"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count))
        {
            throw new InvalidInputException("Give the interval in minutes, hours or days, such as 30m, 6h or 1d.");
        }

        return char.ToLowerInvariant(match.Groups["unit"].Value[0]) switch
        {
            'm' => TimeSpan.FromMinutes(count),
            'h' => TimeSpan.FromHours(count),
            _ => TimeSpan.FromDays(count),
        };
    }

    /// <summary>An interval in the largest whole unit, such as "6 hours".</summary>
    public static string Words(TimeSpan interval) =>
        interval.TotalDays % 1 == 0 ? Count((int)interval.TotalDays, "day")
        : interval.TotalHours % 1 == 0 ? Count((int)interval.TotalHours, "hour")
        : Count((int)interval.TotalMinutes, "minute");

    private static string Count(int count, string unit) => count == 1 ? $"1 {unit}" : $"{count} {unit}s";

    [GeneratedRegex(@"^(?<count>\d{1,6})\s*(?<unit>m|min|minutes?|h|hours?|d|days?)$", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex Pattern();
}
