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
}
