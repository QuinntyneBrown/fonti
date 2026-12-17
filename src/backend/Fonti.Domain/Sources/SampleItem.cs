namespace Fonti.Domain.Sources;

/// <summary>One item read from a source when it was found, so that the owner can judge it (L2-002).</summary>
public sealed record SampleItem(string Title, DateTimeOffset? Start, string? Venue, string? Url);
