namespace Fonti.Domain.Tags;

/// <summary>
/// What a record's tags must satisfy to be found (L2-079): a tree of "has this tag", "all of",
/// "any of" and "not". The pill finder builds one with <see cref="Chosen"/>; a typed query can
/// build any other.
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
