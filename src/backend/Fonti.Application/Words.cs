namespace Fonti.Application;

/// <summary>Lists as a person writes them.</summary>
public static class Words
{
    /// <summary>"a", "a and b", or "a, b and c".</summary>
    public static string List(IReadOnlyList<string> items) => items.Count switch
    {
        0 => string.Empty,
        1 => items[0],
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} and {items[^1]}",
    };
}
