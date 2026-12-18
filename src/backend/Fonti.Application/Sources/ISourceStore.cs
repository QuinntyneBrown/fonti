using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>Keeps sources and their topics in the catalog.</summary>
public interface ISourceStore
{
    /// <summary>What the source's last successful run left for its next, or <see cref="SourceMemory.None"/>. Only a job reads it (L2-017, L2-019).</summary>
    Task<SourceMemory> MemoryAsync(string id, CancellationToken cancellationToken);

    /// <summary>Keeps what a successful run leaves for the next one, in place of what the last one left.</summary>
    Task RememberAsync(string id, SourceMemory memory, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a source that was found for a topic. If the catalog already has its address, however it
    /// is written, that source is linked to the topic instead and nothing else about it changes.
    /// </summary>
    Task<SavedSource> SaveAsync(Source found, Topic topic, CancellationToken cancellationToken);

    /// <summary>The source with its topics, or null if there is none with that ID.</summary>
    Task<Source?> FindAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// Changes a source and saves it. If another run changes its state at the same time, the change
    /// is made again on what that run saved.
    /// </summary>
    /// <returns>The changed source, or null if there is none with that ID.</returns>
    Task<Source?> ChangeAsync(string id, Action<Source> change, CancellationToken cancellationToken);

    /// <summary>
    /// Changes many sources in one save (L2-070). A change that returns a reason leaves that source as it was.
    /// Their topics are not read, so that 10,000 sources change within 5 seconds: a change must not use them.
    /// </summary>
    /// <returns>Why each source that was not changed was not, by ID. A missing source says so.</returns>
    Task<IReadOnlyDictionary<string, string>> ChangeManyAsync(IReadOnlyList<string> ids, Func<Source, string?> change, CancellationToken cancellationToken);

    /// <summary>The sources that match every filter given, by ID.</summary>
    Task<IReadOnlyList<SourceSummary>> ListAsync(SourceFilter filter, CancellationToken cancellationToken);

    /// <summary>Every topic, by its slug.</summary>
    Task<IReadOnlyList<TopicSummary>> ListTopicsAsync(CancellationToken cancellationToken);

    /// <summary>Every approved source, or those in one topic, in the order they were found.</summary>
    Task<IReadOnlyList<Source>> ListApprovedAsync(string? topic, CancellationToken cancellationToken);
}

/// <param name="Source">The source as the catalog has it.</param>
/// <param name="Added">False if it was already in the catalog.</param>
public sealed record SavedSource(Source Source, bool Added);

/// <summary>A command named a source that is not in the catalog.</summary>
public sealed class SourceNotFoundException() : InvalidInputException("No source with that ID.");

public sealed record SourceFilter
{
    public string? Topic { get; init; }

    public SourceState? State { get; init; }

    public SourceType? Type { get; init; }

    /// <summary>Only sources that need attention (L2-035).</summary>
    public bool NeedsAttention { get; init; }

    public bool IsEmpty => this == new SourceFilter();
}

/// <param name="Source">The source with its topics.</param>
/// <param name="LastRun">How its last run stands, or null if it has never run.</param>
public sealed record SourceSummary(Source Source, RunResult? LastRun);

public sealed record TopicSummary(Topic Topic, IReadOnlyDictionary<SourceState, int> Sources)
{
    public int Total => Sources.Values.Sum();
}
