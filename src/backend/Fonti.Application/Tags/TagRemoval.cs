using Fonti.Domain;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;

namespace Fonti.Application.Tags;

/// <summary>What merging or deleting a tag would touch, as the dialogs show it before the owner confirms.</summary>
/// <param name="Shared">Each other tag that shares a record with the tag, by ID.</param>
public sealed record TagUseView(IReadOnlyList<SharedTagView> Shared, IReadOnlyList<ViewReferenceView> Views);

/// <param name="Records">How many sources, job runs and campaigns hold both tags.</param>
public sealed record SharedTagView(string Id, int Records);

/// <param name="LeavesOut">The view shows sources without the tag; otherwise it shows sources with it.</param>
public sealed record ViewReferenceView(string Name, bool LeavesOut);

/// <summary>How many records of each kind lost a deleted tag, and the saved views that still filter by it.</summary>
public sealed record TagDeletedView(int Sources, int Jobs, int Campaigns, IReadOnlyList<ViewReferenceView> Views);

/// <summary>Merges one tag into another and deletes a tag, and says beforehand what either would touch (L2-082).</summary>
public sealed class TagRemoval(ITagRemover remover, ITagStore tags)
{
    public const string SameTag = "Choose another tag to merge into.";
    public const string NoDestination = "The tag to merge into is no longer there.";

    /// <exception cref="NotFoundException">There is no tag with that ID.</exception>
    public async Task<TagUseView> UseAsync(string id, CancellationToken cancellationToken)
    {
        var use = await remover.UseAsync(Number(id), cancellationToken) ?? throw new NotFoundException(TagCatalog.NoSuchTag);
        return new TagUseView(
            [.. use.Shared.OrderBy(shared => shared.Key).Select(shared => new SharedTagView(Tag.IdOf(shared.Key), shared.Value))],
            Shown(use.Views));
    }

    /// <returns>The tag that stays, with its use after the merge.</returns>
    /// <exception cref="InvalidInputException">Both IDs name one tag, or the tag to merge into is not there.</exception>
    /// <exception cref="NotFoundException">There is no tag with that ID.</exception>
    public async Task<TagView> MergeAsync(string id, string? into, CancellationToken cancellationToken)
    {
        var number = Number(id);
        var destination = Tag.NumberIn(into ?? "") ?? throw new InvalidInputException(NoDestination);
        if (destination == number)
        {
            throw new InvalidInputException(SameTag);
        }

        return await remover.MergeAsync(number, destination, cancellationToken) switch
        {
            TagMergeResult.NoTag => throw new NotFoundException(TagCatalog.NoSuchTag),
            TagMergeResult.NoDestination => throw new InvalidInputException(NoDestination),
            _ => TagCatalog.Shown((await tags.ListAsync(cancellationToken)).Single(use => use.Tag.Number == destination)),
        };
    }

    /// <exception cref="NotFoundException">There is no tag with that ID.</exception>
    public async Task<TagDeletedView> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        var lost = await remover.DeleteAsync(Number(id), cancellationToken) ?? throw new NotFoundException(TagCatalog.NoSuchTag);
        return new TagDeletedView(lost.Sources, lost.Jobs, lost.Campaigns, Shown(lost.Views));
    }

    private static int Number(string id) => Tag.NumberIn(id) ?? throw new NotFoundException(TagCatalog.NoSuchTag);

    private static IReadOnlyList<ViewReferenceView> Shown(IReadOnlyList<ViewReference> views) =>
        [.. views.Select(view => new ViewReferenceView(view.Name, view.Reference == TagReference.LeavesOut))];
}
