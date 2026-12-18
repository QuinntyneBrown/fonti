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
    /// Makes a filter by a tag follow the tag to its new name (L2-078), or to the tag it was merged
    /// into (L2-082), naming a tag once. Only the <c>tag=</c> filter changes: a <c>tag:</c> word in
    /// the search is text the owner typed.
    /// </summary>
    /// <param name="from">The lookup name the tag had.</param>
    /// <param name="to">The name it has now.</param>
    /// <returns>Whether the view changed.</returns>
    public bool RenameTag(string from, string to)
    {
        var pairs = Query.Split('&');
        for (var i = 0; i < pairs.Length; i++)
        {
            if (pairs[i].StartsWith(TagFilter, StringComparison.Ordinal) && Values(pairs[i]).Any(v => v.Lookup == from))
            {
                var renamed = Values(pairs[i]).Select(v => v.Lookup == from ? v with { Text = (v.Not ? "!" : "") + Uri.EscapeDataString(to), Lookup = Tags.Tag.LookupOf(to) } : v);
                pairs[i] = TagFilter + string.Join(',', renamed.DistinctBy(v => (v.Not, v.Lookup)).Select(v => v.Text));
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

    /// <summary>How the view's <c>tag=</c> filter names a tag (L2-082), or null if it does not.</summary>
    /// <param name="lookup">The tag's lookup name.</param>
    public TagReference? ReferenceTo(string lookup)
    {
        var named = Query.Split('&').Where(pair => pair.StartsWith(TagFilter, StringComparison.Ordinal)).SelectMany(Values).Where(v => v.Lookup == lookup).ToList();
        return named.Count == 0 ? null : named.TrueForAll(v => v.Not) ? TagReference.LeavesOut : TagReference.Needs;
    }

    private const string TagFilter = "tag=";

    /// <summary>The values of a <c>tag=a,!b</c> filter: each as it is written, whether it leaves the tag out, and the tag's lookup name.</summary>
    private static IEnumerable<(string Text, bool Not, string Lookup)> Values(string pair) =>
        pair[TagFilter.Length..].Split(',').Select(value =>
        {
            var text = Uri.UnescapeDataString(value.Replace('+', ' ')).Trim();
            var not = text.StartsWith('!');
            return (value, not, Tags.Tag.LookupOf(not ? text[1..] : text));
        });
}

/// <summary>How a saved view's filter names a tag.</summary>
public enum TagReference
{
    /// <summary>The view shows sources that hold the tag.</summary>
    Needs,

    /// <summary>The view shows sources that do not hold the tag.</summary>
    LeavesOut,
}
