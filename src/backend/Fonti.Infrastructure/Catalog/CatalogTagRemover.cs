using Fonti.Application.Tags;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// Merges and deletes tags in the catalog (L2-082). Each change is gathered on one context and
/// saved once, which the catalog keeps whole or not at all.
/// </summary>
public sealed class CatalogTagRemover(IDbContextFactory<CatalogContext> catalogs) : ITagRemover
{
    public async Task<TagRemovalUse?> UseAsync(int number, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (await catalog.Tags.AsNoTracking().SingleOrDefaultAsync(t => t.Number == number, cancellationToken) is not { } tag)
        {
            return null;
        }

        var shared = await (
                from held in catalog.TagAssignments
                where held.TagNumber == number
                join other in catalog.TagAssignments on new { held.Kind, held.RecordId } equals new { other.Kind, other.RecordId }
                where other.TagNumber != number
                group other by other.TagNumber into byTag
                select new { Number = byTag.Key, Records = byTag.Count() })
            .ToListAsync(cancellationToken);
        return new TagRemovalUse(shared.ToDictionary(s => s.Number, s => s.Records), await ReferencesAsync(catalog, tag, cancellationToken));
    }

    public async Task<TagMergeResult> MergeAsync(int number, int into, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (await catalog.Tags.SingleOrDefaultAsync(t => t.Number == number, cancellationToken) is not { } tag)
        {
            return TagMergeResult.NoTag;
        }

        if (number == into || await catalog.Tags.SingleOrDefaultAsync(t => t.Number == into, cancellationToken) is not { } destination)
        {
            return TagMergeResult.NoDestination;
        }

        var moving = await catalog.TagAssignments.Where(a => a.TagNumber == number).ToListAsync(cancellationToken);
        var there = (await catalog.TagAssignments.AsNoTracking().Where(a => a.TagNumber == into).Select(a => new { a.Kind, a.RecordId }).ToListAsync(cancellationToken))
            .Select(a => (a.Kind, a.RecordId)).ToHashSet();
        foreach (var assignment in moving)
        {
            // An assignment is named by its tag, so it is replaced, not changed. A record that holds both keeps the one it has.
            catalog.TagAssignments.Remove(assignment);
            if (there.Add((assignment.Kind, assignment.RecordId)))
            {
                catalog.TagAssignments.Add(new TagAssignment(assignment.Kind, assignment.RecordId, destination, assignment.Position));
            }
        }

        foreach (var view in await catalog.SavedViews.ToListAsync(cancellationToken))
        {
            view.RenameTag(tag.LookupName, destination.Name);
        }

        catalog.Tags.Remove(tag);
        await catalog.SaveChangesAsync(cancellationToken);
        return TagMergeResult.Merged;
    }

    public async Task<TagDeleted?> DeleteAsync(int number, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (await catalog.Tags.SingleOrDefaultAsync(t => t.Number == number, cancellationToken) is not { } tag)
        {
            return null;
        }

        // Removed by name, not left to the cascade, so that every catalog does the same.
        var held = await catalog.TagAssignments.Where(a => a.TagNumber == number).ToListAsync(cancellationToken);
        var views = await ReferencesAsync(catalog, tag, cancellationToken);
        catalog.TagAssignments.RemoveRange(held);
        catalog.Tags.Remove(tag);
        await catalog.SaveChangesAsync(cancellationToken);
        int Lost(RecordKind kind) => held.Count(a => a.Kind == kind);
        return new TagDeleted(Lost(RecordKind.Source), Lost(RecordKind.Job), Lost(RecordKind.Campaign), views);
    }

    /// <summary>The saved views that filter by the tag, in the owner's order.</summary>
    private static async Task<IReadOnlyList<ViewReference>> ReferencesAsync(CatalogContext catalog, Tag tag, CancellationToken cancellationToken)
    {
        var views = await catalog.SavedViews.AsNoTracking().OrderBy(v => v.Position).ThenBy(v => v.Number).ToListAsync(cancellationToken);
        return [.. views.Select(view => (view.Name, Reference: view.ReferenceTo(tag.LookupName)))
            .Where(view => view.Reference is not null)
            .Select(view => new ViewReference(view.Name, view.Reference!.Value))];
    }
}
