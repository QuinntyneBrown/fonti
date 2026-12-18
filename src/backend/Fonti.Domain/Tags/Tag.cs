using System.Globalization;
using System.Text.RegularExpressions;

namespace Fonti.Domain.Tags;

/// <summary>
/// A tag of the owner's, shared by every source, job run and campaign it is put on (L2-077).
/// It stays in the catalog when nothing holds it.
/// </summary>
public sealed partial class Tag
{
    /// <summary>Who creates every tag: Fonti has one local owner.</summary>
    public const string Owner = "owner";

    public const string NameRule = "Use 1 to 40 letters, digits, spaces or hyphens.";
    public const int MostOnARecord = 20;
    public const string TooMany = "A record can have at most 20 tags.";

    private const string Prefix = "tag_";

    /// <param name="name">The name as <see cref="NameOf"/> keeps it.</param>
    /// <param name="createdAt">Null for a tag from before Fonti kept the time.</param>
    public Tag(string name, DateTimeOffset? createdAt, TagColour colour = TagColour.Slate, string createdBy = Owner)
    {
        Name = name;
        LookupName = LookupOf(name);
        CreatedAt = createdAt;
        Colour = colour;
        CreatedBy = createdBy;
    }

    public int Number { get; private set; }

    /// <summary>Never changes, whatever the tag is renamed to.</summary>
    public string Id => $"{Prefix}{Number:0000}";

    /// <summary>The name as it is shown.</summary>
    public string Name { get; private set; }

    /// <summary>The name as it is found: no two tags share one.</summary>
    public string LookupName { get; private set; }

    public TagColour Colour { get; private set; }

    public string? Description { get; private set; }

    public string CreatedBy { get; private set; }

    /// <summary>Null for a tag from before Fonti kept the time.</summary>
    public DateTimeOffset? CreatedAt { get; private set; }

    /// <summary>The name as it is kept, or null if it breaks the rule (L2-063).</summary>
    public static string? NameOf(string name)
    {
        var kept = LookupOf(name);
        return NamePattern().IsMatch(kept) ? kept : null;
    }

    /// <summary>What two spellings of one tag share: trimmed, single spaces, lower case.</summary>
    public static string LookupOf(string name) => Spaces().Replace(name.Trim(), " ").ToLowerInvariant();

    public static int? NumberIn(string id) =>
        id.StartsWith(Prefix, StringComparison.Ordinal)
        && int.TryParse(id.AsSpan(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && id == $"{Prefix}{number:0000}"
            ? number
            : null;

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N} \-]{0,39}$")]
    private static partial Regex NamePattern();
}

/// <summary>Fonti's tag colours, as the design system names them.</summary>
public enum TagColour
{
    Spring,
    Sky,
    Amber,
    Plum,
    Clay,
    Slate,
}
