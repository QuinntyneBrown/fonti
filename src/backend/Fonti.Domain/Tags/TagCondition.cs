namespace Fonti.Domain.Tags;

/// <summary>
/// What a record must satisfy to be found (L2-079): a tree of "has this tag", "all of", "any of"
/// and "not". The pill finder builds one with <see cref="Chosen"/>. A typed query (L2-081) builds
/// any other, and can also ask for a record's kind, title and status.
/// </summary>
public abstract record TagCondition
{
    /// <summary>
    /// The search of the pill finder: all or any of the tags a record must have, and none of the
    /// tags to leave out. A left-out tag always wins. With no tag needed, only the left-out tags
    /// count, so with nothing chosen every record is found.
    /// </summary>
    public static TagCondition Chosen(IReadOnlyList<int> needed, IReadOnlyList<int> leftOut, bool any)
    {
        var has = needed.Select(TagCondition (number) => new HasTag(number)).ToList();
        List<TagCondition> parts = has.Count == 0 ? [] : [any ? new AnyOf(has) : new AllOf(has)];
        parts.AddRange(leftOut.Select(number => new NotOf(new HasTag(number))));
        return new AllOf(parts);
    }
}

/// <summary>The record holds the tag with this number.</summary>
public sealed record HasTag(int Number) : TagCondition;

/// <summary>Every condition holds. With none, it holds for every record.</summary>
public sealed record AllOf(IReadOnlyList<TagCondition> Of) : TagCondition;

/// <summary>At least one condition holds. With none, it holds for no record.</summary>
public sealed record AnyOf(IReadOnlyList<TagCondition> Of) : TagCondition;

/// <summary>The condition does not hold.</summary>
public sealed record NotOf(TagCondition Of) : TagCondition;

/// <summary>The record is of this kind (L2-081).</summary>
public sealed record IsKind(RecordKind Kind) : TagCondition;

/// <summary>The record's title is the text, or contains it, whatever its capitals (L2-081).</summary>
/// <param name="Whole">The title is the text; otherwise it contains it.</param>
public sealed record Titled(string Text, bool Whole) : TagCondition
{
    public bool Holds(string title) => Whole ? title.Equals(Text, StringComparison.OrdinalIgnoreCase) : title.Contains(Text, StringComparison.OrdinalIgnoreCase);
}

/// <summary>The record's status, as a list shows it, such as needs-attention, is the text or contains it (L2-081).</summary>
/// <param name="Whole">The status is the text; otherwise it contains it.</param>
public sealed record InStatus(string Text, bool Whole) : TagCondition
{
    public bool Holds(string status) => Whole ? status.Equals(Text, StringComparison.OrdinalIgnoreCase) : status.Contains(Text, StringComparison.OrdinalIgnoreCase);
}
