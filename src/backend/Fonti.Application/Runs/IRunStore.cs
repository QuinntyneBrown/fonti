using Fonti.Domain.Runs;

namespace Fonti.Application.Runs;

/// <summary>Keeps run records in the catalog.</summary>
public interface IRunStore
{
    /// <summary>Saves a new run and gives it its ID.</summary>
    Task AddAsync(Run run, CancellationToken cancellationToken);

    Task UpdateAsync(Run run, CancellationToken cancellationToken);

    /// <summary>The runs that match, newest first.</summary>
    Task<IReadOnlyList<Run>> ListAsync(RunFilter filter, CancellationToken cancellationToken);

    /// <summary>How many runs match, by result. The filter's results, skip and limit are ignored.</summary>
    Task<IReadOnlyDictionary<RunResult, int>> CountAsync(RunFilter filter, CancellationToken cancellationToken);

    /// <param name="id">Such as run_0042.</param>
    Task<Run?> FindAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// What each source's job runs that started from <paramref name="since"/> until <paramref name="until"/> did,
    /// with every event its runs ever wrote, by source ID (L2-064). A source with no runs is left out.
    /// </summary>
    Task<IReadOnlyDictionary<string, SourceRunFacts>> FactsAsync(DateTimeOffset since, DateTimeOffset until, CancellationToken cancellationToken);

    /// <summary>Changes whenever a run is added or ends, so that facts read before can be kept until then.</summary>
    Task<(int Newest, int Ended)> VersionAsync(CancellationToken cancellationToken);
}

/// <param name="Recent">What its runs in the window did, for the score.</param>
/// <param name="EventsWritten">Every event its runs ever wrote.</param>
/// <param name="LastError">The error of its latest run in the window, if that run failed.</param>
public sealed record SourceRunFacts(Fonti.Domain.Sources.RunStats Recent, int EventsWritten, string? LastError);

public sealed record RunFilter
{
    public string? SourceId { get; init; }

    public bool FailedOnly { get; init; }

    /// <summary>Only runs with one of these results, such as the running and queued jobs.</summary>
    public IReadOnlyList<RunResult>? Results { get; init; }

    /// <summary>Only runs that started at or after this time.</summary>
    public DateTimeOffset? StartedSince { get; init; }

    public RunKind? Kind { get; init; }

    /// <summary>Only runs of one of these sources.</summary>
    public IReadOnlyList<string>? SourceIds { get; init; }

    /// <summary>How many matching runs to pass over, for a page.</summary>
    public int Skip { get; init; }

    public int Limit { get; init; } = 50;
}
