namespace Fonti.Domain.Sources;

/// <summary>The version of a page a source answered with, which a conditional request names (L2-019).</summary>
public sealed record PageVersion(string? ETag, string? LastModified);
