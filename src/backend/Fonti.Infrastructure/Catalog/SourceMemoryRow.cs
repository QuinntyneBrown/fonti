namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// A source's <see cref="Domain.Sources.SourceMemory"/> as the catalog keeps it, in a table of its own so that
/// listing sources never reads it (L2-060). Versions and fingerprints are JSON objects.
/// </summary>
public sealed class SourceMemoryRow
{
    public int SourceNumber { get; set; }

    public string? Cursor { get; set; }

    public string Versions { get; set; } = "{}";

    public string Fingerprints { get; set; } = "{}";
}
