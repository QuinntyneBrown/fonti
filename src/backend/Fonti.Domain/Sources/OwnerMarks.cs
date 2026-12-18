namespace Fonti.Domain.Sources;

/// <summary>The marks a bulk action can change, taken before it so that Undo can put them back (L2-070).</summary>
public sealed record OwnerMarks(bool Favourite, int? Rating, IReadOnlyList<string> Tags, Visibility Visibility, bool Troubleshooting, DateTimeOffset? SnoozedUntil)
{
    public bool Equals(OwnerMarks? other) =>
        other is not null && Favourite == other.Favourite && Rating == other.Rating && Tags.SequenceEqual(other.Tags)
        && Visibility == other.Visibility && Troubleshooting == other.Troubleshooting && SnoozedUntil == other.SnoozedUntil;

    public override int GetHashCode() => HashCode.Combine(Favourite, Rating, Tags.Count, Visibility, Troubleshooting, SnoozedUntil);
}

/// <summary>The mark a bulk action changes, so that Undo puts back only that one (L2-070).</summary>
public enum MarkField
{
    Favourite,
    Rating,
    Tags,
    Visibility,
    Troubleshooting,
    Snooze,
}
