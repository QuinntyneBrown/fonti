// Acceptance Test
// Traces to: L2-082, L2-077
// Description: a merge or a delete that the catalog cannot save changes nothing: no assignment
// is moved or lost, no saved view is rewritten and both tags are still there.

using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Fonti.Infrastructure.Catalog;
using Fonti.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class TagRemovalTests
{
    private readonly FakeCatalog catalog = new();
    private readonly CatalogTagStore tags;

    public TagRemovalTests() => tags = new CatalogTagStore(catalog, new MovableClock());

    [Fact]
    public async Task A_merge_or_a_delete_that_cannot_be_saved_changes_nothing()
    {
        await tags.AssignAsync(RecordKind.Source, "src_0001", "Drop-ins", default);
        await tags.AssignAsync(RecordKind.Campaign, "cmp_0001", "Drop-ins", default);
        await tags.AssignAsync(RecordKind.Campaign, "cmp_0001", "Drop-in", default);
        await using (var seeded = catalog.CreateDbContext())
        {
            seeded.SavedViews.Add(new SavedView("Drop-ins", "tag=drop-ins"));
            await seeded.SaveChangesAsync();
        }

        var broken = new CatalogTagRemover(catalog.With(new FullDisk()));

        await Assert.ThrowsAsync<DbUpdateException>(() => broken.MergeAsync(1, 2, default));
        await Assert.ThrowsAsync<DbUpdateException>(() => broken.DeleteAsync(1, default));

        Assert.Equal(
            [("Drop-in", 0, 0, 1), ("Drop-ins", 1, 0, 1)],
            (await tags.ListAsync(default)).Select(use => (use.Tag.Name, use.Sources, use.Jobs, use.Campaigns)));
        Assert.Equal(["Drop-ins"], (await tags.OfAsync(RecordKind.Source, "src_0001", default)).Select(t => t.Name));
        Assert.Equal(["Drop-ins", "Drop-in"], (await tags.OfAsync(RecordKind.Campaign, "cmp_0001", default)).Select(t => t.Name));
        await using var after = catalog.CreateDbContext();
        Assert.Equal("tag=drop-ins", (await after.SavedViews.SingleAsync()).Query);
    }

    /// <summary>Refuses every save, as a disk with no room does.</summary>
    private sealed class FullDisk : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            throw new DbUpdateException("database or disk is full");
    }
}
