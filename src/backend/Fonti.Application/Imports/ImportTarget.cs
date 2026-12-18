using Fonti.Domain.Events;

namespace Fonti.Application.Imports;

/// <summary>A database that fonti import writes to, kept in the settings (L2-022).</summary>
/// <param name="Kind">sqlite, postgres or sqlserver.</param>
/// <param name="Path">The SQLite file.</param>
/// <param name="ConnectionEnv">The environment variable that holds a server's connection string. The string itself is never stored.</param>
public sealed record ImportTarget(string Name, string Kind, string? Path = null, string? ConnectionEnv = null)
{
    public const string Sqlite = "sqlite";
    public const string Postgres = "postgres";
    public const string SqlServer = "sqlserver";

    public static IReadOnlyList<string> Kinds { get; } = [Sqlite, Postgres, SqlServer];
}

/// <summary>Opens a target's fonti_events table, creating it on first use.</summary>
public interface IImportTargets
{
    /// <param name="connection">The server's connection string, or null for SQLite.</param>
    Task<IEventTable> OpenAsync(ImportTarget target, string? connection, CancellationToken cancellationToken);
}

/// <summary>
/// The fonti_events table within one transaction. Nothing reaches the table until
/// <see cref="CommitAsync"/>, and disposing it uncommitted rolls everything back (L2-021).
/// </summary>
public interface IEventTable : IAsyncDisposable
{
    Task<OggioEvent?> FindAsync(string externalId, CancellationToken cancellationToken);

    Task InsertAsync(OggioEvent found, CancellationToken cancellationToken);

    Task UpdateAsync(OggioEvent found, CancellationToken cancellationToken);

    Task CommitAsync(CancellationToken cancellationToken);
}

/// <summary>Reads a Fonti file and checks it against Oggio's format, one event at a time (L2-021, L2-032).</summary>
public interface IEventFileReader
{
    /// <summary>Each problem with its JSON path, such as "$.events[0].url must be an https:// address."; none if the file fits.</summary>
    Task<IReadOnlyList<string>> CheckAsync(string path, CancellationToken cancellationToken);

    /// <summary>The file's events, one at a time.</summary>
    /// <exception cref="InvalidDataException">The file does not fit Oggio's format.</exception>
    IAsyncEnumerable<OggioEvent> ReadAsync(string path, CancellationToken cancellationToken);
}
