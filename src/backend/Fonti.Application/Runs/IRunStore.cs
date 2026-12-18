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
}

public sealed record RunFilter
{
    public string? SourceId { get; init; }

    public bool FailedOnly { get; init; }

    /// <summary>Only runs with one of these results, such as the running and queued jobs.</summary>
    public IReadOnlyList<RunResult>? Results { get; init; }

    /// <summary>Only runs that started at or after this time.</summary>
    public DateTimeOffset? StartedSince { get; init; }

    public RunKind? Kind { get; init; }

    public int Limit { get; init; } = 50;
}
