namespace Fonti.Infrastructure;

/// <summary>Writes a JSON pointer, such as /events/0/url, as the JSON path the owner reads: $.events[0].url.</summary>
internal static class JsonPaths
{
    public static string From(string pointer) => string.Concat(pointer.Split('/').Skip(1)
        .Select(part => part.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal))
        .Select(part => part.All(char.IsAsciiDigit) ? $"[{part}]" : $".{part}")
        .Prepend("$"));
}
