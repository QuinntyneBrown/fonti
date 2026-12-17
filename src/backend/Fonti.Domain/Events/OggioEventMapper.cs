using System.Globalization;
using Fonti.Domain.Sources;

namespace Fonti.Domain.Events;

/// <summary>
/// Turns an item into an event in Oggio's format (L2-049). A value that breaks Oggio's rules is left
/// out, with a note for the run record (L2-020).
/// </summary>
public static class OggioEventMapper
{
    public const int LongestTitle = 120;

    public static (OggioEvent Event, IReadOnlyList<string> Notes) Map(SourceItem item, string sourceId, Uri listing, TimeZoneInfo zone, Placement placement)
    {
        List<string> notes = [];
        string? Broken(string field, string rule)
        {
            notes.Add($"{item.Key}: {field} {rule}, so it was left out.");
            return null;
        }

        var title = item.Title?.Trim();
        var start = EventValues.Time(item.Start, zone);
        var end = EventValues.Time(item.End, zone);
        var ages = EventValues.Ages(item.Ages);
        var online = placement.Area == Placement.Online;
        return (new OggioEvent
        {
            ExternalId = EventValues.ExternalId(sourceId, item.Key),
            Title = title is { Length: > LongestTitle } ? Broken("title", $"is longer than {LongestTitle} characters") : Text(title),
            Start = start is null ? null : start.HasTime ? Iso(start.At) : Broken("start", "has a date but no time"),
            End = end is null ? null
                : !end.HasTime ? Broken("end", "has a date but no time")
                : start is { HasTime: true } && end.At <= start.At ? Broken("end", "is not after start")
                : Iso(end.At),
            Venue = online ? Placement.Online : Text(item.Venue),
            Area = placement.Area,
            Organiser = Text(item.Organiser),
            AgeMin = ages?.Min,
            AgeMax = ages?.Max,
            Price = EventValues.Price(item.Price),
            Category = placement.Category,
            Url = Https(item.Url) ?? Https(listing),
            Image = item.Image is null ? null : Https(item.Image) ?? Broken("image", "is not an HTTPS address"),
        }, notes);
    }

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Https(Uri? address) => address is { Scheme: "https" } ? address.AbsoluteUri : null;

    private static string Iso(DateTimeOffset at) => at.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
}
