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

    public const int Longest = 60;
    public const int LongestDescription = 200;
    public const string NameRule = "Use 1 to 60 letters, digits, spaces or hyphens.";
    public const string ColourRule = "Choose Spring, Sky, Amber, Plum, Clay or Slate.";
    public const string DescriptionRule = "Keep the meaning to 200 characters or fewer.";
    public const int MostOnARecord = 20;
    public const string TooMany = "A record can have at most 20 tags.";

    private const string Prefix = "tag_";

    /// <param name="name">The name as <see cref="NameOf"/> keeps it.</param>
    /// <param name="createdAt">Null for a tag from before Fonti kept the time.</param>
    public Tag(string name, DateTimeOffset? createdAt, TagColour colour = TagColour.Slate, string createdBy = Owner)
    {
        Name = Kept(name);
        LookupName = LookupOf(name);
        CreatedAt = createdAt;
        Colour = colour;
        CreatedBy = createdBy;
    }

    public int Number { get; private set; }

    /// <summary>Never changes, whatever the tag is renamed to.</summary>
    public string Id => IdOf(Number);

    /// <summary>The name as it is shown.</summary>
    public string Name { get; private set; }

    /// <summary>The name as it is found: no two tags share one.</summary>
    public string LookupName { get; private set; }

    public TagColour Colour { get; private set; }

    public string? Description { get; private set; }

    public string CreatedBy { get; private set; }

    /// <summary>Null for a tag from before Fonti kept the time.</summary>
    public DateTimeOffset? CreatedAt { get; private set; }

    /// <summary>The name as it is kept, with its capitals, or null if it breaks the rule (L2-063, L2-078).</summary>
    public static string? NameOf(string name)
    {
        var kept = Kept(name);
        return NamePattern().IsMatch(kept) ? kept : null;
    }

    /// <summary>What two spellings of one tag share: trimmed, single spaces, lower case.</summary>
    public static string LookupOf(string name) => Kept(name).ToLowerInvariant();

    /// <summary>What is said when another tag has the name, whatever its capitals.</summary>
    /// <param name="name">That tag's name, as it is written.</param>
    public static string Taken(string name) => $"“{name}” already exists.";

    /// <param name="name">A name that <see cref="NameOf"/> accepts.</param>
    public void Rename(string name)
    {
        Name = Kept(name);
        LookupName = LookupOf(name);
    }

    public void Recolour(TagColour colour) => Colour = colour;

    /// <summary>Keeps what the tag means, or nothing if it is blank.</summary>
    /// <returns>Why it was refused, or null.</returns>
    public string? Describe(string? description)
    {
        var kept = description?.Trim();
        if (kept?.Length > LongestDescription)
        {
            return DescriptionRule;
        }

        Description = string.IsNullOrEmpty(kept) ? null : kept;
        return null;
    }

    /// <summary>The ID of the tag with that number, such as tag_0001.</summary>
    public static string IdOf(int number) => $"{Prefix}{number:0000}";

    private static string Kept(string name) => Spaces().Replace(name.Trim(), " ");

    public static int? NumberIn(string id) =>
        id.StartsWith(Prefix, StringComparison.Ordinal)
        && int.TryParse(id.AsSpan(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && id == $"{Prefix}{number:0000}"
            ? number
            : null;

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N} \-]{0,59}$")]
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
