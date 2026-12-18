namespace Fonti.Domain.Sources;

/// <summary>A named list of sources that the owner keeps by hand, in the order they choose (L2-068).</summary>
public sealed class Collection(string name)
{
    public const int LongestName = 60;
    public const string NameRule = "Give a name of 1 to 60 characters.";

    private List<string> sourceIds = [];

    public int Number { get; private set; }

    public string Id => $"col_{Number}";

    public string Name { get; private set; } = name;

    /// <summary>Where it is in the owner's list of collections, from 0.</summary>
    public int Position { get; set; }

    /// <summary>Its sources, in the owner's order.</summary>
    public IReadOnlyList<string> SourceIds => sourceIds;

    /// <summary>The name as it is kept, or null if it breaks the rule.</summary>
    public static string? NameOf(string? name) =>
        name?.Trim() is { Length: > 0 and <= LongestName } kept ? kept : null;

    public static int? NumberIn(string id) =>
        id.StartsWith("col_", StringComparison.Ordinal) && int.TryParse(id.AsSpan(4), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : null;

    public void Rename(string name) => Name = name;

    /// <summary>Adds the sources it does not hold yet at the end.</summary>
    /// <returns>Those that were added.</returns>
    public IReadOnlyList<string> Add(IEnumerable<string> ids)
    {
        var kept = sourceIds.ToHashSet();
        var added = ids.Distinct().Where(id => !kept.Contains(id)).ToList();
        sourceIds = [.. sourceIds, .. added];
        return added;
    }

    /// <returns>Those that were removed.</returns>
    public IReadOnlyList<string> Remove(IEnumerable<string> ids)
    {
        var kept = sourceIds.ToHashSet();
        var gone = ids.Where(kept.Contains).Distinct().ToList();
        sourceIds = [.. sourceIds.Except(gone)];
        return gone;
    }

    /// <summary>
    /// Puts the sources named in that order, in the places they already hold, so that the others keep
    /// theirs: a page, or a search, can be reordered without moving what it does not show (L2-068).
    /// </summary>
    public void Order(IReadOnlyList<string> ids)
    {
        var kept = sourceIds.ToHashSet();
        var named = ids.Where(kept.Contains).Distinct().ToList();
        var moving = named.ToHashSet();
        using var next = named.GetEnumerator();
        sourceIds = [.. sourceIds.Select(id => moving.Contains(id) && next.MoveNext() ? next.Current : id)];
    }
}
