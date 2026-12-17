namespace Fonti.Domain.Sources;

/// <summary>
/// One piece of data an adapter read from a source, with only what the source states (L2-011).
/// Times are ISO 8601 as the source gives them: with an offset only if it gives one, and a date
/// alone for a day.
/// </summary>
/// <param name="Key">Stays the same in every run for the same piece of data.</param>
public sealed record SourceItem(string Key)
{
    public string? Title { get; init; }

    /// <summary>The item's own page.</summary>
    public Uri? Url { get; init; }

    public string? Start { get; init; }

    public string? End { get; init; }

    public string? Venue { get; init; }

    public string? Organiser { get; init; }

    /// <summary>The price as the source words it, such as "Free" or "$12".</summary>
    public string? Price { get; init; }

    /// <summary>The ages as the source words them.</summary>
    public string? Ages { get; init; }

    public Uri? Image { get; init; }

    /// <summary>Plain text, without markup.</summary>
    public string? Description { get; init; }

    /// <summary>When the source published the item. This is not when an event takes place.</summary>
    public DateTimeOffset? Published { get; init; }
}
