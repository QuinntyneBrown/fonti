using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Fonti.Domain.Sources;

namespace Fonti.Adapters.BuiltIn;

/// <summary>Turns one RSS item or Atom entry into an item, from what it states. Elements are found by their local name.</summary>
internal static partial class FeedItems
{
    // Event modules and calendar exports name the times in these ways, most specific first.
    private static readonly string[] Starts = ["startdate", "dtstart", "start_date_local", "start_date", "localstart", "start"];
    private static readonly string[] Ends = ["enddate", "dtend", "end_date_local", "end_date", "localend", "end"];

    private static readonly Dictionary<string, string> Zones = new(StringComparer.OrdinalIgnoreCase)
    {
        ["UT"] = "+00:00", ["GMT"] = "+00:00", ["Z"] = "+00:00", ["EST"] = "-05:00", ["EDT"] = "-04:00", ["CST"] = "-06:00",
        ["CDT"] = "-05:00", ["MST"] = "-07:00", ["MDT"] = "-06:00", ["PST"] = "-08:00", ["PDT"] = "-07:00",
    };

    public static SourceItem? From(XElement entry, Uri feed)
    {
        var title = Plain(Child(entry, "title")?.Value);
        var published = Time(Child(entry, "pubDate", "published", "updated", "date")?.Value);
        var guid = Child(entry, "guid", "id")?.Value.Trim();
        var about = entry.Attributes().FirstOrDefault(a => a.Name.LocalName == "about")?.Value;
        var url = Link(entry, feed) ?? (Child(entry, "guid")?.Attribute("isPermaLink")?.Value != "false" ? Web(feed, guid) : null);
        var key = Text(guid) ?? Text(about) ?? Text(Child(entry, "link")?.Value)
            ?? (title is null ? null : published is { } at ? $"{title}|{at:O}" : title);
        if (key is null)
        {
            return null;
        }

        return new SourceItem(key)
        {
            Title = title,
            Url = url,
            Start = EventTime(entry, Starts),
            End = EventTime(entry, Ends),
            Venue = Plain(Named(Child(entry, "location", "venue"))),
            Organiser = Plain(Named(Child(entry, "organizer", "organiser"))),
            Image = Image(entry, feed),
            Description = Plain(Child(entry, "description", "summary", "content", "encoded")?.Value),
            Published = published,
        };
    }

    private static XElement? Child(XElement entry, params string[] names) =>
        names.Select(name => entry.Elements().FirstOrDefault(e => e.Name.LocalName == name && (e.HasElements || e.Value.Trim().Length > 0)))
            .FirstOrDefault(e => e is not null);

    /// <summary>A location can be a name, or an element with a name in it.</summary>
    private static string? Named(XElement? element) =>
        element is null ? null : element.HasElements ? element.Elements().FirstOrDefault(e => e.Name.LocalName == "name")?.Value : element.Value;

    /// <summary>The entry's own page: an RSS link, or an Atom link that is not to the entry itself.</summary>
    private static Uri? Link(XElement entry, Uri feed)
    {
        var links = entry.Elements().Where(e => e.Name.LocalName == "link").ToList();
        return links.Select(l => Web(feed, l.Value)).FirstOrDefault(u => u is not null)
            ?? links.Where(l => l.Attribute("rel")?.Value is null or "alternate").Select(l => Web(feed, l.Attribute("href")?.Value)).FirstOrDefault(u => u is not null);
    }

    private static Uri? Image(XElement entry, Uri feed) => entry.Elements()
        .Where(e => e.Name.LocalName switch
        {
            "enclosure" => e.Attribute("type")?.Value.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false,
            "content" => e.Attribute("medium")?.Value == "image" || (e.Attribute("type")?.Value.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false),
            "thumbnail" => true,
            _ => false,
        })
        .Select(e => Web(feed, e.Attribute("url")?.Value))
        .FirstOrDefault(u => u is not null);

    private static Uri? Web(Uri feed, string? value) =>
        !string.IsNullOrWhiteSpace(value) && Uri.TryCreate(feed, value.Trim(), out var url) && url.Scheme is "http" or "https" && url.IsAbsoluteUri ? url : null;

    private static string? EventTime(XElement entry, string[] names)
    {
        var value = Child(entry, names)?.Value.Trim();
        if (value is not null && ClockTime().IsMatch(value) && Child(entry, "date")?.Value.Trim() is { } day && IsoDate().IsMatch(day))
        {
            value = $"{day}T{value}";
        }

        return Normalise(value);
    }

    /// <summary>ISO 8601, with the offset only if the feed gives one, and a date alone for a day.</summary>
    internal static string? Normalise(string? value)
    {
        if (value is null)
        {
            return null;
        }

        if (Basic().Match(value) is { Success: true } basic)
        {
            value = $"{basic.Groups[1]}-{basic.Groups[2]}-{basic.Groups[3]}"
                + (basic.Groups[4].Success ? $"T{basic.Groups[4]}:{basic.Groups[5]}:{basic.Groups[6]}{basic.Groups[7]}" : string.Empty);
        }

        if (Iso().Match(value) is { Success: true } iso)
        {
            if (!iso.Groups["time"].Success)
            {
                return DateOnly.TryParseExact(iso.Groups["date"].Value, "yyyy-MM-dd", out _) ? iso.Groups["date"].Value : null;
            }

            var local = $"{iso.Groups["date"].Value}T{iso.Groups["time"].Value}";
            if (!DateTime.TryParse(local, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            {
                return null;
            }

            var offset = iso.Groups["zone"].Value switch
            {
                "" => string.Empty,
                "Z" => "+00:00",
                var zone when zone.Length == 5 => $"{zone[..3]}:{zone[3..]}",
                var zone => zone,
            };
            return time.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) + offset;
        }

        return Time(value)?.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
    }

    /// <summary>An RFC 822 date, as RSS has it, or an ISO 8601 one with an offset.</summary>
    internal static DateTimeOffset? Time(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = DayName().Replace(value.Trim(), string.Empty);
        text = Zone().Replace(text, match => Zones.TryGetValue(match.Groups[1].Value, out var offset) ? $" {offset}" : match.Value);
        text = ShortOffset().Replace(text, "$1$2:$3");
        return HasOffset().IsMatch(text) && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var time)
            ? time
            : null;
    }

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Markup becomes plain text, because feeds often put HTML, and HTML escaped twice, in their text.</summary>
    internal static string? Plain(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var text = WebUtility.HtmlDecode(value);
        text = BlockTag().Replace(text, " ");
        text = AnyTag().Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text);
        return Text(Space().Replace(text, " "));
    }

    [GeneratedRegex(@"^(\d{4})(\d{2})(\d{2})(?:T(\d{2})(\d{2})(\d{2})(Z?))?$")]
    private static partial Regex Basic();

    [GeneratedRegex(@"^(?<date>\d{4}-\d{2}-\d{2})(?:[T ](?<time>\d{2}:\d{2}(?::\d{2}(?:\.\d+)?)?)(?<zone>Z|[+-]\d{2}:?\d{2})?)?$")]
    private static partial Regex Iso();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")]
    private static partial Regex IsoDate();

    [GeneratedRegex(@"^\d{1,2}:\d{2}(:\d{2})?$")]
    private static partial Regex ClockTime();

    [GeneratedRegex(@"^[A-Za-z]{3},\s*")]
    private static partial Regex DayName();

    [GeneratedRegex(@"\s([A-Za-z]{1,3})$")]
    private static partial Regex Zone();

    [GeneratedRegex(@"(\s)([+-]\d{2})(\d{2})$")]
    private static partial Regex ShortOffset();

    [GeneratedRegex(@"[+-]\d{2}:\d{2}$")]
    private static partial Regex HasOffset();

    [GeneratedRegex(@"</?(?:p|div|br|li|ul|ol|h[1-6]|tr|td|th|table|section|article|blockquote)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockTag();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex AnyTag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();
}
