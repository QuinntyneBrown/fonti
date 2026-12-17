namespace Fonti.Domain.Sources;

/// <summary>One item read from a source when it was found, so that the owner can judge it (L2-002).</summary>
/// <param name="Fits">Whether the agent found it to be in the area and on the topic. Null if it did not say.</param>
public sealed record SampleItem(string Title, DateTimeOffset? Start, string? Venue, string? Url, bool? Fits = null);
