using Fonti.Domain.Sources;

namespace Fonti.Adapters.BuiltIn;

/// <summary>Builds an item from the fields a mapping names, for the adapters that read tables and JSON.</summary>
internal static class MappedItem
{
    /// <summary>The item's fields that a mapping can name, besides its key.</summary>
    public static readonly IReadOnlyList<string> Fields = ["title", "url", "start", "end", "venue", "organiser", "price", "ages", "image", "description"];

    /// <param name="key">The item's key.</param>
    /// <param name="field">The text of one field, or null.</param>
    /// <param name="page">The address the item was read from, against which links are resolved.</param>
    public static SourceItem Build(string key, Func<string, string?> field, Uri page) => new(key)
    {
        Title = FeedItems.Plain(field("title")),
        Url = Link(field("url"), page),
        Start = FeedItems.Normalise(Text(field("start"))),
        End = FeedItems.Normalise(Text(field("end"))),
        Venue = FeedItems.Plain(field("venue")),
        Organiser = FeedItems.Plain(field("organiser")),
        Price = FeedItems.Plain(field("price")),
        Ages = FeedItems.Plain(field("ages")),
        Image = Link(field("image"), page),
        Description = FeedItems.Plain(field("description")),
    };

    public static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>A web address, resolved against the page. Anything but http and https is left out.</summary>
    public static Uri? Link(string? value, Uri page) =>
        Text(value) is { } text && Uri.TryCreate(page, text, out var link) && (link.Scheme == Uri.UriSchemeHttps || link.Scheme == Uri.UriSchemeHttp)
            ? link
            : null;

    /// <summary>The address with one query parameter set to a value, replacing any it had.</summary>
    public static Uri WithQuery(Uri url, string name, string value)
    {
        var kept = url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(pair => !pair.StartsWith(name + "=", StringComparison.Ordinal) && pair != name);
        return new Uri(url.GetLeftPart(UriPartial.Path) + "?" + string.Join('&', kept.Append($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}")));
    }
}
