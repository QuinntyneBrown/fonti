using Fonti.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// Reads and writes which records hold which tags. Everything that keeps a tag on a source, a job
/// run or a campaign does it here, so that all of them use the same tags (L2-077).
/// </summary>
internal static class TagRows
{
    /// <summary>The names of each record's tags in order, by record ID.</summary>
    /// <param name="ids">The records to read, or null for every record of the kind.</param>
    public static async Task<ILookup<string, string>> NamesAsync(
        CatalogContext catalog, RecordKind kind, IReadOnlyCollection<string>? ids, CancellationToken cancellationToken)
    {
        var assignments = catalog.TagAssignments.AsNoTracking().Where(a => a.Kind == kind);
        if (ids is { Count: 1 })
        {
            var id = ids.First();
            assignments = assignments.Where(a => a.RecordId == id);
        }
        else if (ids is not null)
        {
            assignments = assignments.Where(a => ids.Contains(a.RecordId));
        }

        var rows = await assignments.OrderBy(a => a.Position).ThenBy(a => a.TagNumber)
            .Select(a => new { a.RecordId, a.Tag.Name })
            .ToListAsync(cancellationToken);
        return rows.ToLookup(r => r.RecordId, r => r.Name);
    }

    /// <summary>
    /// Makes each record hold the tags named, in that order, adding a tag that is not in the catalog
    /// and never removing one. Nothing is saved: the caller saves it with whatever else it changed.
    /// </summary>
    /// <param name="names">By record ID, names that <see cref="Tag.NameOf"/> accepts.</param>
    /// <param name="now">When a tag added here was created, or null if that is not known.</param>
    /// <returns>The names as the catalog shows them, by record ID.</returns>
    public static async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> SetAsync(
        CatalogContext catalog, RecordKind kind, IReadOnlyDictionary<string, IReadOnlyList<string>> names, DateTimeOffset? now, CancellationToken cancellationToken)
    {
        var ids = names.Keys.ToList();
        var tags = (await catalog.Tags.ToListAsync(cancellationToken)).ToDictionary(t => t.LookupName);
        var held = (await catalog.TagAssignments.Where(a => a.Kind == kind && ids.Contains(a.RecordId)).ToListAsync(cancellationToken))
            .ToLookup(a => a.RecordId);
        var shown = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var (id, wanted) in names)
        {
            var before = held[id].ToDictionary(a => a.Tag);
            var after = new List<Tag>();
            foreach (var name in wanted)
            {
                var lookup = Tag.LookupOf(name);
                if (!tags.TryGetValue(lookup, out var tag))
                {
                    tags[lookup] = tag = new Tag(name, now);
                    catalog.Tags.Add(tag);
                }

                if (after.Contains(tag))
                {
                    continue;
                }

                if (before.Remove(tag, out var assignment))
                {
                    assignment.Position = after.Count;
                }
                else
                {
                    catalog.TagAssignments.Add(new TagAssignment(kind, id, tag, after.Count));
                }

                after.Add(tag);
            }

            catalog.TagAssignments.RemoveRange(before.Values);
            shown[id] = [.. after.Select(t => t.Name)];
        }

        return shown;
    }
}
