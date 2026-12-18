using Fonti.Application.Tags;
using Fonti.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>Keeps the owner's tags and their assignments in the catalog (L2-077).</summary>
public sealed class CatalogTagStore(IDbContextFactory<CatalogContext> catalogs, TimeProvider clock) : ITagStore
{
    public async Task<IReadOnlyList<TagUse>> ListAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var tags = await catalog.Tags.AsNoTracking().OrderBy(t => t.LookupName).ToListAsync(cancellationToken);
        var counts = (await catalog.TagAssignments
                .GroupBy(a => new { a.TagNumber, a.Kind })
                .Select(g => new { g.Key.TagNumber, g.Key.Kind, Count = g.Count() })
                .ToListAsync(cancellationToken))
            .ToDictionary(c => (c.TagNumber, c.Kind), c => c.Count);
        return [.. tags.Select(t => new TagUse(
            t,
            counts.GetValueOrDefault((t.Number, RecordKind.Source)),
            counts.GetValueOrDefault((t.Number, RecordKind.Job)),
            counts.GetValueOrDefault((t.Number, RecordKind.Campaign))))];
    }

    public async Task<IReadOnlyList<Tag>> OfAsync(RecordKind kind, string recordId, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.TagAssignments.AsNoTracking()
            .Where(a => a.Kind == kind && a.RecordId == recordId)
            .OrderBy(a => a.Position).ThenBy(a => a.TagNumber)
            .Select(a => a.Tag)
            .ToListAsync(cancellationToken);
    }

    public async Task<string?> AssignAsync(RecordKind kind, string recordId, string name, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var held = (await TagRows.NamesAsync(catalog, kind, [recordId], cancellationToken))[recordId].ToList();
        var lookup = Tag.LookupOf(name);
        if (held.Exists(h => Tag.LookupOf(h) == lookup))
        {
            return null;
        }

        if (held.Count >= Tag.MostOnARecord)
        {
            return Tag.TooMany;
        }

        var names = new Dictionary<string, IReadOnlyList<string>> { [recordId] = [.. held, name] };
        await TagRows.SetAsync(catalog, kind, names, clock.GetUtcNow(), cancellationToken);
        await catalog.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<TagChange> AddAsync(string name, TagColour colour, string? description, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (await TakenByAsync(catalog, name, null, cancellationToken) is { } other)
        {
            return new TagChange(null, other);
        }

        var tag = new Tag(name, clock.GetUtcNow(), colour);
        if (tag.Describe(description) is { } refusal)
        {
            return new TagChange(null, Refusal: refusal);
        }

        catalog.Tags.Add(tag);
        await catalog.SaveChangesAsync(cancellationToken);
        return new TagChange(tag);
    }

    public async Task<TagChange?> ChangeAsync(int number, string name, TagColour colour, string? description, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (await catalog.Tags.SingleOrDefaultAsync(t => t.Number == number, cancellationToken) is not { } tag)
        {
            return null;
        }

        if (await TakenByAsync(catalog, name, number, cancellationToken) is { } other)
        {
            return new TagChange(null, other);
        }

        var before = tag.LookupName;
        tag.Rename(name);
        tag.Recolour(colour);
        if (tag.Describe(description) is { } refusal)
        {
            return new TagChange(null, Refusal: refusal);
        }

        if (tag.LookupName != before)
        {
            foreach (var view in await catalog.SavedViews.ToListAsync(cancellationToken))
            {
                view.RenameTag(before, tag.Name);
            }
        }

        await catalog.SaveChangesAsync(cancellationToken);
        return new TagChange(tag);
    }

    /// <summary>The name of the tag, other than that one, that the name would find.</summary>
    private static async Task<string?> TakenByAsync(CatalogContext catalog, string name, int? except, CancellationToken cancellationToken)
    {
        var lookup = Tag.LookupOf(name);
        return (await catalog.Tags.AsNoTracking().FirstOrDefaultAsync(t => t.LookupName == lookup && t.Number != except, cancellationToken))?.Name;
    }

    public async Task UnassignAsync(RecordKind kind, string recordId, int tagNumber, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var held = await catalog.TagAssignments
            .Where(a => a.Kind == kind && a.RecordId == recordId && a.TagNumber == tagNumber)
            .ToListAsync(cancellationToken);
        catalog.TagAssignments.RemoveRange(held);
        await catalog.SaveChangesAsync(cancellationToken);
    }
}
