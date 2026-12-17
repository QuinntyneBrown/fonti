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

    public int Limit { get; init; } = 50;
}
