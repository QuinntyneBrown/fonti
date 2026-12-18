namespace Fonti.Domain.Sources;

/// <summary>A search, filters, sort, grouping and columns the owner saved under a name (L2-069).</summary>
/// <param name="query">The Sources screen's address query, such as tag=library&amp;sort=-score.</param>
public sealed class SavedView(string name, string query)
{
    public const int LongestQuery = 2000;

    public int Number { get; private set; }

    public string Id => $"view_{Number}";

    public string Name { get; private set; } = name;

    public string Query { get; private set; } = query;

    /// <summary>Where it is in the owner's list of views, from 0.</summary>
    public int Position { get; set; }

    public static int? NumberIn(string id) =>
        id.StartsWith("view_", StringComparison.Ordinal) && int.TryParse(id.AsSpan(5), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : null;

    public void Rename(string name) => Name = name;

    public void Show(string query) => Query = query;

    /// <summary>
    /// Makes a filter by a tag follow the tag to its new name (L2-078). Only the <c>tag=</c> filter
    /// changes: a <c>tag:</c> word in the search is text the owner typed.
    /// </summary>
    /// <param name="from">The lookup name the tag had.</param>
    /// <param name="to">The name it has now.</param>
    /// <returns>Whether the view changed.</returns>
    public bool RenameTag(string from, string to)
    {
        var pairs = Query.Split('&');
        for (var i = 0; i < pairs.Length; i++)
        {
            if (pairs[i].StartsWith("tag=", StringComparison.Ordinal))
            {
                pairs[i] = "tag=" + string.Join(',', pairs[i][4..].Split(',').Select(value => Renamed(value, from, to)));
            }
        }

        var query = string.Join('&', pairs);
        if (query == Query)
        {
            return false;
        }

        Query = query;
        return true;
    }

    private static string Renamed(string value, string from, string to)
    {
        var text = Uri.UnescapeDataString(value.Replace('+', ' ')).Trim();
        var not = text.StartsWith('!');
        return Tags.Tag.LookupOf(not ? text[1..] : text) == from ? (not ? "!" : "") + Uri.EscapeDataString(to) : value;
    }
}
