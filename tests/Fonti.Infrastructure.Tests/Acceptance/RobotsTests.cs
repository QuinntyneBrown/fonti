// Acceptance Test
// Traces to: L2-023
// Description: the client reads robots.txt before anything else on a host, obeys it and its
// Crawl-delay, treats one it cannot read as disallowing everything, and keeps it for 24 hours.

using Fonti.Application.Fetching;
using Fonti.Infrastructure.Catalog;
using Fonti.Infrastructure.Http;
using Fonti.Infrastructure.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Tests.Acceptance;

public class RobotsTests
{
    private const string Robots = "https://library.example/robots.txt";
    private const string Feed = "https://library.example/events.rss";

    private readonly FakeClock clock = new();
    private readonly FakeWeb web;

    public RobotsTests() => web = new FakeWeb(clock).Answers(Feed, () => FakeWeb.Page("<rss/>", "application/rss+xml"));

    [Theory]
    [InlineData("User-agent: *\nDisallow: /events")]
    [InlineData("User-agent: *\nAllow: /\n\nUser-agent: fonti\nDisallow: /")]
    public async Task A_disallowed_path_is_refused_and_never_requested(string rules)
    {
        web.Answers(Robots, () => FakeWeb.Page(rules, "text/plain"));

        var failure = await Assert.ThrowsAsync<FetchException>(() => web.Client().FetchAsync(new FetchRequest(new Uri(Feed)), default));

        Assert.Equal("Blocked by robots.txt", failure.Message);
        Assert.Equal(FetchFailure.BlockedByRobots, failure.Failure);
        Assert.Empty(web.PageVisits);
    }

    [Fact]
    public async Task Crawl_delay_sets_the_time_between_requests()
    {
        web.Answers(Robots, () => FakeWeb.Page("User-agent: *\nCrawl-delay: 7", "text/plain"));
        var client = web.Client();

        await Fetch(client);
        await Fetch(client);

        var visits = web.PageVisits.ToList();
        Assert.True(visits[1].At - visits[0].At >= TimeSpan.FromSeconds(7));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(403)]
    public async Task A_robots_file_that_cannot_be_read_disallows_the_host(int status)
    {
        web.Answers(Robots, () => FakeWeb.Status(status));

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(web.Client()));

        Assert.Equal(FetchFailure.BlockedByRobots, failure.Failure);
        Assert.Empty(web.PageVisits);
    }

    [Fact]
    public async Task A_robots_file_that_never_arrives_disallows_the_host()
    {
        web.NeverAnswers(Robots);

        var failure = await Assert.ThrowsAsync<FetchException>(() =>
            Fetch(web.Client(options: new PoliteHttpOptions { Timeout = TimeSpan.FromMilliseconds(20) })));

        Assert.Equal(FetchFailure.BlockedByRobots, failure.Failure);
    }

    [Fact]
    public async Task No_robots_file_allows_everything()
    {
        await Fetch(web.Client());

        Assert.Single(web.PageVisits);
    }

    [Fact]
    public async Task Robots_is_kept_for_24_hours_across_runs()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var contexts = new Contexts(new DbContextOptionsBuilder<CatalogContext>().UseSqlite(connection).Options);
        await new CatalogMigrator(contexts.CreateDbContext()).MigrateAsync(default);
        web.Answers(Robots, () => FakeWeb.Page("User-agent: *\nAllow: /", "text/plain"));

        await Fetch(web.Client(new CatalogRobotsStore(contexts)));
        clock.Advance(TimeSpan.FromHours(23));
        await Fetch(web.Client(new CatalogRobotsStore(contexts)));
        Assert.Single(web.Visits, v => v.Url == Robots);

        clock.Advance(TimeSpan.FromHours(2));
        await Fetch(web.Client(new CatalogRobotsStore(contexts)));
        Assert.Equal(2, web.Visits.Count(v => v.Url == Robots));
    }

    private static async Task Fetch(PoliteHttpClient client)
    {
        await using var result = await client.FetchAsync(new FetchRequest(new Uri(Feed)), default);
    }

    private sealed class Contexts(DbContextOptions<CatalogContext> options) : IDbContextFactory<CatalogContext>
    {
        public CatalogContext CreateDbContext() => new(options);
    }
}
