// Acceptance Test
// Traces to: L2-006, L2-007, L2-009
// Description: a source found again is linked to the new topic and not added, however its address
// is written, and a feed keeps the page that links to it as its origin. Two reviews of one source
// at the same time do not overwrite each other.

using Fonti.Application.Sources;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.Catalog;
using Fonti.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class SourceCatalogTests
{
    private static readonly Topic Libraries = Topic.Named("Toronto public library events");
    private static readonly Topic Babies = Topic.Named("Baby storytimes");

    private readonly FakeCatalog catalog = new();
    private readonly CatalogSourceStore store;

    public SourceCatalogTests() => store = new CatalogSourceStore(catalog);

    [Fact]
    public async Task A_new_source_gets_the_next_ID_and_starts_as_proposed()
    {
        var first = await store.SaveAsync(Feed("https://a.example/rss"), Libraries, default);
        var second = await store.SaveAsync(Feed("https://b.example/rss"), Libraries, default);

        Assert.Equal(("src_0001", true), (first.Source.Id, first.Added));
        Assert.Equal(("src_0002", true), (second.Source.Id, second.Added));
        Assert.Equal(SourceState.Proposed, (await store.FindAsync("src_0002", default))!.State);
    }

    [Fact]
    public async Task A_source_found_for_a_second_topic_is_linked_and_not_added()
    {
        await store.SaveAsync(Feed("https://library.example/events"), Libraries, default);

        var again = await store.SaveAsync(Feed("https://WWW.library.example/events/?utm_source=x#top"), Babies, default);

        Assert.Equal(("src_0001", false), (again.Source.Id, again.Added));
        var only = Assert.Single(await store.ListAsync(new SourceFilter(), default)).Source;
        Assert.Equal(["baby-storytimes", "toronto-public-library-events"], only.Topics.Select(t => t.Slug).Order());
        Assert.Equal("https://library.example/events", only.EntryUrl.AbsoluteUri);
    }

    [Fact]
    public async Task A_source_found_twice_for_one_topic_changes_nothing()
    {
        await store.SaveAsync(Feed("https://library.example/events"), Libraries, default);
        await store.SaveAsync(Feed("https://library.example/events"), Libraries, default);

        Assert.Single(Assert.Single(await store.ListAsync(new SourceFilter(), default)).Source.Topics);
    }

    [Fact]
    public async Task A_source_that_another_run_adds_first_is_linked()
    {
        var race = new LostRace(() => store.SaveAsync(Feed("https://library.example/events"), Libraries, default));

        var saved = await new CatalogSourceStore(race.On(catalog)).SaveAsync(Feed("https://library.example/events"), Babies, default);

        var only = Assert.Single(await store.ListAsync(new SourceFilter(), default)).Source;
        Assert.Equal((only.Id, false), (saved.Source.Id, saved.Added));
        Assert.Equal(2, only.Topics.Count);
    }

    [Fact]
    public async Task A_topic_that_another_run_adds_first_is_shared()
    {
        var race = new LostRace(() => store.SaveAsync(Feed("https://a.example/rss"), Topic.Named("Baby storytimes"), default));

        var saved = await new CatalogSourceStore(race.On(catalog)).SaveAsync(Feed("https://b.example/rss"), Babies, default);

        Assert.True(saved.Added);
        Assert.Equal(2, Assert.Single(await store.ListTopicsAsync(default)).Total);
    }

    [Fact]
    public async Task A_catalog_that_cannot_be_written_is_reported()
    {
        var failing = new LostRace(() => Task.CompletedTask) { Always = true };

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new CatalogSourceStore(failing.On(catalog)).SaveAsync(Feed("https://library.example/events"), Babies, default));
    }

    [Fact]
    public async Task A_feed_and_the_page_that_links_to_it_are_both_kept()
    {
        var page = new Uri("https://library.example/events");
        await store.SaveAsync(new Source("Library events", page, SourceType.Html), Libraries, default);

        var feed = await store.SaveAsync(new Source("Library feed", new Uri("https://library.example/events.rss"), SourceType.Rss) { Origin = page }, Libraries, default);

        Assert.True(feed.Added);
        Assert.Equal(2, (await store.ListAsync(new SourceFilter(), default)).Count);
        Assert.Equal(page, (await store.FindAsync(feed.Source.Id, default))!.Origin);
    }

    [Fact]
    public async Task A_review_is_decided_again_when_another_run_changes_the_source_first()
    {
        var at = new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
        await store.SaveAsync(Feed("https://library.example/events"), Libraries, default);
        var rejectedFirst = new Meanwhile(() => store.ChangeAsync("src_0001", s => s.Reject("Outside the area", at), default));
        string? refusal = null;

        var source = await new CatalogSourceStore(catalog.With(rejectedFirst)).ChangeAsync("src_0001", s => refusal = s.Approve(null, at), default);

        Assert.Equal("Only a proposed source can be approved. This one is rejected.", refusal);
        Assert.Equal(SourceState.Rejected, source!.State);
        var saved = (await store.FindAsync("src_0001", default))!;
        Assert.Equal((SourceState.Rejected, null), (saved.State, saved.ApprovedAt));
    }

    private static Source Feed(string url) => new("Library", new Uri(url), SourceType.Rss);

    /// <summary>Refuses the first save, as the unique index does, after another run has saved.</summary>
    private sealed class LostRace(Func<Task> other) : SaveChangesInterceptor
    {
        private bool lost;

        public bool Always { get; init; }

        public IDbContextFactory<CatalogContext> On(FakeCatalog catalog) => catalog.With(this);

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!lost || Always)
            {
                lost = true;
                await other();
                throw new DbUpdateException("UNIQUE constraint failed: Sources.CanonicalUrl");
            }

            return result;
        }
    }

    /// <summary>Lets another run save just before the first save.</summary>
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
