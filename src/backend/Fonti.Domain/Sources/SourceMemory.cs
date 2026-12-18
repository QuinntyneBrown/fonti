namespace Fonti.Domain.Sources;

/// <summary>
/// What a source's last successful run leaves for its next (L2-017, L2-019). It is kept apart from the
/// source, because only a job reads it and it grows with the source: a fingerprint for every event.
/// </summary>
/// <param name="Cursor">Where the adapter stopped, which the next run gets.</param>
/// <param name="Versions">The ETag and Last-Modified that each address answered with, by address.</param>
/// <param name="Fingerprints">A fingerprint of each event the source gave, by external ID, so that an unchanged event is not written again.</param>
public sealed record SourceMemory(string? Cursor, IReadOnlyDictionary<string, PageVersion> Versions, IReadOnlyDictionary<string, string> Fingerprints)
{
    /// <summary>What a source that has never run successfully remembers.</summary>
    public static SourceMemory None { get; } = new(null, new Dictionary<string, PageVersion>(), new Dictionary<string, string>());
}
