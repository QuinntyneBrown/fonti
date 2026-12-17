namespace Fonti.Domain.Events;

/// <summary>
/// One event in Oggio's import format (L2-020), with Oggio's field names in Oggio's order. A value the
/// source does not state is null and is left out of the file.
/// </summary>
public sealed record OggioEvent
{
    public required string ExternalId { get; init; }

    public string? Title { get; init; }

    /// <summary>ISO 8601 with an offset.</summary>
    public string? Start { get; init; }

    public string? End { get; init; }

    public string? Venue { get; init; }

    public string? Area { get; init; }

    public string? Organiser { get; init; }

    public int? AgeMin { get; init; }

    public int? AgeMax { get; init; }

    /// <summary>0 for free.</summary>
    public decimal? Price { get; init; }

    public string? Category { get; init; }

    public string? Url { get; init; }

    public string? Image { get; init; }

    /// <summary>The first 16 hexadecimal characters of the SHA-256 of the event's JSON: the same for the same values.</summary>
    public string Fingerprint() =>
        Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(this)))[..16];
}

/// <summary>Where a profile places an event: the name of its category and its area, either of which may be unknown.</summary>
/// <param name="Area">A municipality's name, <see cref="Online"/>, or null if the area is not known.</param>
public sealed record Placement(string? Category, string? Area)
{
    public const string Online = "Online";

    /// <summary>A source in no profile: neither a category nor an area is written.</summary>
    public static Placement Unplaced { get; } = new(null, null);
}

/// <summary>Why an item was not written (L2-039, L2-040, L2-042, L2-050).</summary>
public static class LeftOutBecause
{
    public const string OutOfScope = "Out of scope";
    public const string OutsideTheArea = "Outside the area";
    public const string Undated = "Undated";
    public const string Ended = "Ended";
    public const string Duplicate = "Duplicate";

    /// <summary>The same as when the source last gave it (L2-017).</summary>
    public const string Unchanged = "Unchanged";

    /// <summary>The order in which counts are shown.</summary>
    public static IReadOnlyList<string> Order { get; } = [OutOfScope, OutsideTheArea, Undated, Ended, Duplicate, Unchanged];
}
