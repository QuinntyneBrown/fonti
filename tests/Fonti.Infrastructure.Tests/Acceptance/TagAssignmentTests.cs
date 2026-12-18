// Acceptance Test
// Traces to: L2-077, L2-063, L2-005
// Description: an assignment belongs to one record, named by its kind and its ID together; what
// Fonti does by itself, such as a job or a discovery saving a source, leaves the owner's tags
// alone; and an upgrade that fails leaves the catalog as it was.

using Fonti.Application.Sources;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Fonti.Infrastructure.Catalog;
using Fonti.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class TagAssignmentTests
{
    private static readonly Topic Babies = Topic.Named("Baby storytimes");

    private readonly FakeCatalog catalog = new();
    private readonly MovableClock clock = new();
    private readonly CatalogTagStore tags;
    private readonly CatalogSourceStore sources;

    public TagAssignmentTests()
    {
        tags = new CatalogTagStore(catalog, clock);
        sources = new CatalogSourceStore(catalog, clock);
    }

    [Fact]
    public async Task Records_of_different_kinds_with_the_same_ID_never_share_an_assignment()
    {
        await tags.AssignAsync(RecordKind.Source, "7", "prenatal", default);
        await tags.AssignAsync(RecordKind.Job, "7", "toronto", default);
        await tags.AssignAsync(RecordKind.Campaign, "7", "prenatal", default);
        await tags.AssignAsync(RecordKind.Campaign, "run_0001", "drop-in", default);

        await tags.UnassignAsync(RecordKind.Source, "7", 1, default);

        Assert.Empty(await tags.OfAsync(RecordKind.Source, "7", default));
        Assert.Equal(["toronto"], (await tags.OfAsync(RecordKind.Job, "7", default)).Select(t => t.Name));
        Assert.Equal(["prenatal"], (await tags.OfAsync(RecordKind.Campaign, "7", default)).Select(t => t.Name));
        Assert.Empty(await tags.OfAsync(RecordKind.Job, "run_0001", default));
        Assert.Equal(
            [("drop-in", 0, 0, 1), ("prenatal", 0, 0, 1), ("toronto", 0, 1, 0)],
            (await tags.ListAsync(default)).Select(use => (use.Tag.Name, use.Sources, use.Jobs, use.Campaigns)));
    }

    [Fact]
    public async Task Assigning_a_tag_twice_however_it_is_spelled_changes_nothing()
    {
        Assert.Null(await tags.AssignAsync(RecordKind.Job, "run_0001", "prenatal", default));
        Assert.Null(await tags.AssignAsync(RecordKind.Job, "run_0001", "Prenatal", default));

        Assert.Equal(["tag_0001"], (await tags.OfAsync(RecordKind.Job, "run_0001", default)).Select(t => t.Id));
        Assert.Single(await tags.ListAsync(default));
    }

    [Fact]
    public async Task A_job_that_saves_a_source_keeps_the_tag_the_owner_added_meanwhile()
    {
        var at = clock.GetUtcNow();
        await sources.SaveAsync(Feed(), Babies, default);
        await sources.ChangeAsync("src_0001", s => s.Tag("prenatal"), default);
        var ownerTags = new Meanwhile(() => sources.ChangeAsync("src_0001", s => s.Tag("toronto"), default));

        // The job read the source before the owner tagged it, and saves what it read.
        var ran = await new CatalogSourceStore(catalog.With(ownerTags), clock).ChangeAsync("src_0001", s => s.Ran(new JobRun(at, Succeeded: true, Items: 3, Complete: true)), default);

        Assert.Equal(at, ran!.LastRunAt);
        var saved = (await sources.FindAsync("src_0001", default))!;
        Assert.Equal(at, saved.LastRunAt);
        Assert.Equal(["prenatal", "toronto"], saved.Tags);
    }

    [Fact]
    public async Task A_source_that_is_found_again_keeps_its_tags()
    {
        await sources.SaveAsync(Feed(), Babies, default);
        await sources.ChangeAsync("src_0001", s => s.Tag("prenatal"), default);

        var again = await sources.SaveAsync(Feed(), Topic.Named("Toronto public library events"), default);

        Assert.False(again.Added);
        Assert.Equal(["prenatal"], again.Source.Tags);
        Assert.Equal(["prenatal"], (await sources.ListAsync(new SourceFilter(), default)).Single().Source.Tags);
        Assert.Single(await tags.ListAsync(default));
    }

    [Fact]
    public async Task A_tag_of_a_source_shows_through_the_tag_catalog_and_the_other_way()
    {
        await sources.SaveAsync(Feed(), Babies, default);
        await sources.ChangeAsync("src_0001", s => s.Tag("prenatal"), default);

        await tags.AssignAsync(RecordKind.Source, "src_0001", "toronto", default);

        Assert.Equal(["prenatal", "toronto"], (await sources.FindAsync("src_0001", default))!.Tags);
        Assert.Equal(["prenatal", "toronto"], (await tags.OfAsync(RecordKind.Source, "src_0001", default)).Select(t => t.Name));
    }

    [Fact]
    public async Task An_upgrade_that_fails_leaves_the_catalog_as_it_was()
    {
        var database = new FakeCatalogDatabase("1_Create", "2_AddTagCatalog");
        database.Applied.Add("1_Create");

        var failure = await Assert.ThrowsAsync<CatalogException>(() =>
            new CatalogMigrator(database, [new Failing()]).MigrateAsync(CancellationToken.None));

        Assert.Contains("left unchanged", failure.Message);
        Assert.Equal(["1_Create"], database.Applied);
        Assert.False(database.IsOpen);
    }

    private static Source Feed() => new("Library", new Uri("https://library.example/events"), SourceType.Rss);

    private sealed class Failing : ICatalogUpgrade
    {
        public Task RunAsync(CancellationToken cancellationToken) => throw new DbUpdateException("database is locked");
    }

    /// <summary>Lets the owner save just before the first save.</summary>
    private sealed class Meanwhile(Func<Task> other) : SaveChangesInterceptor
    {
        private bool done;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!done)
            {
                done = true;
                await other();
            }

            return result;
        }
    }
}
