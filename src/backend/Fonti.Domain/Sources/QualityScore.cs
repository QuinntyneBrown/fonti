namespace Fonti.Domain.Sources;

/// <summary>What a source's job runs of the last 30 days did, for its quality score (L2-064).</summary>
/// <param name="Finished">Runs that ended, not counting cancelled ones.</param>
/// <param name="Worked">Of those, the runs that succeeded, with or without new events.</param>
/// <param name="Read">Items the working runs read: written and left out.</param>
/// <param name="Written">Events the working runs wrote.</param>
/// <param name="WithEvents">Working runs that wrote at least one event.</param>
/// <param name="LastWroteAt">When the last run that wrote events started.</param>
public sealed record RunStats(int Finished, int Worked, int Read, int Written, int WithEvents, DateTimeOffset? LastWroteAt)
{
    public static readonly RunStats None = new(0, 0, 0, 0, 0, null);
}

/// <summary>A source's quality from 0 to 100 and the four parts it is made of, each from 0 to 100 (L2-064).</summary>
public sealed record QualityScore(int Total, int Reliability, int Yield, int Freshness, int Completeness)
{
    public const double ReliabilityWeight = 0.40;
    public const double YieldWeight = 0.25;
    public const double FreshnessWeight = 0.20;
    public const double CompletenessWeight = 0.15;

    /// <summary>Events a working run must write for full marks on yield.</summary>
    public const int FullYield = 20;

    /// <summary>Freshness is full for a source that wrote events this recently, and falls to 0 at <see cref="Window"/>.</summary>
    public static readonly TimeSpan Fresh = TimeSpan.FromDays(7);

    public static readonly TimeSpan Window = TimeSpan.FromDays(30);

    /// <summary>The score, or null if no run finished in the window.</summary>
    public static QualityScore? From(RunStats stats, DateTimeOffset now)
    {
        if (stats.Finished == 0)
        {
            return null;
        }

        var reliability = (double)stats.Worked / stats.Finished;
        var yield = stats.Worked == 0 ? 0 : Math.Min(1, (double)stats.Written / stats.Worked / FullYield);
        var freshness = stats.LastWroteAt is not { } wrote ? 0
            : Math.Clamp((Window - (now - wrote)) / (Window - Fresh), 0, 1);
        var completeness = stats.Read == 0 ? 0 : (double)stats.Written / stats.Read;
        var total = (reliability * ReliabilityWeight) + (yield * YieldWeight) + (freshness * FreshnessWeight) + (completeness * CompletenessWeight);
        return new(Percent(total), Percent(reliability), Percent(yield), Percent(freshness), Percent(completeness));
    }

    private static int Percent(double share) => (int)Math.Round(100 * share, MidpointRounding.AwayFromZero);
}
