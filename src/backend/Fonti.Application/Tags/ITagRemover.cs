using Fonti.Domain.Sources;

namespace Fonti.Application.Tags;

/// <summary>
/// Removes a tag from the catalog, by merging it into another tag or by deleting it (L2-082).
/// Each is one save: all of it is kept or none of it. No source, job run or campaign is removed.
/// </summary>
public interface ITagRemover
{
    /// <summary>What merging or deleting the tag would touch, so that the owner is told first.</summary>
    /// <returns>Null if there is no tag with that number.</returns>
    Task<TagRemovalUse?> UseAsync(int number, CancellationToken cancellationToken);

    /// <summary>
    /// Makes every record that holds the tag hold the other in its place, once, makes every saved
    /// view that filters by its name filter by the other's, and removes the tag. The other tag keeps
    /// its own name, colour and description.
    /// </summary>
    /// <param name="number">The tag that is removed.</param>
    /// <param name="into">The tag that stays.</param>
    Task<TagMergeResult> MergeAsync(int number, int into, CancellationToken cancellationToken);

    /// <summary>Removes the tag and every assignment of it. A saved view that filters by it keeps its filter.</summary>
    /// <returns>What lost the tag, or null if there is no tag with that number.</returns>
    Task<TagDeleted?> DeleteAsync(int number, CancellationToken cancellationToken);
}

/// <param name="Shared">By the number of each other tag that shares a record with the tag, how many records hold both.</param>
/// <param name="Views">The saved views that filter by the tag, in the owner's order.</param>
public sealed record TagRemovalUse(IReadOnlyDictionary<int, int> Shared, IReadOnlyList<ViewReference> Views);

/// <summary>A saved view that filters by a tag, and whether it needs the tag or leaves it out.</summary>
public sealed record ViewReference(string Name, TagReference Reference);

public enum TagMergeResult
{
    Merged,

    /// <summary>There is no tag to merge.</summary>
    NoTag,

    /// <summary>There is no tag to merge it into.</summary>
    NoDestination,
}

/// <summary>How many records of each kind lost a deleted tag, and the saved views that still filter by it.</summary>
public sealed record TagDeleted(int Sources, int Jobs, int Campaigns, IReadOnlyList<ViewReference> Views);
