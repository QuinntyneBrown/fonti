using Fonti.Domain.Sources;

namespace Fonti.Application.Runs;

/// <summary>Where jobs write their events (L2-034).</summary>
public interface IEventFiles
{
    /// <summary>A file for one job, which exists under its final name only once it is committed.</summary>
    /// <param name="topic">The topic's slug.</param>
    /// <param name="sourceId">The source's ID.</param>
    /// <param name="at">When the job started, which names the file.</param>
    IEventFile Create(string topic, string sourceId, DateTimeOffset at);

    /// <summary>Deletes temporary files that a job left more than an hour ago, as a crash does.</summary>
    void Sweep();
}

/// <summary>
/// Events written to a temporary file in the folder of their final file. Committing renames it.
/// Disposing it without committing deletes it, so a failed or stopped job leaves nothing.
/// </summary>
public interface IEventFile : IAsyncDisposable
{
    Task WriteAsync(SourceItem item, CancellationToken cancellationToken);

    /// <returns>The final path.</returns>
    Task<string> CommitAsync(CancellationToken cancellationToken);
}
