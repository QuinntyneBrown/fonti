// Acceptance Test
// Traces to: L2-046
// Description: a campaign step's requests, robots.txt and retries included, count against the day's
// budget, and none is sent once it is spent. The per-host rules hold however long a campaign runs.

using Fonti.Application.Campaigns;
using Fonti.Application.Fetching;
using Fonti.Infrastructure.Tests.Fakes;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class CampaignBudgetTests
{
    private const string Robots = "https://library.example/robots.txt";
    private const string Feed = "https://library.example/events.rss";

    private readonly FakeClock clock = new();
    private readonly FakeWeb web;

    public CampaignBudgetTests() => web = new FakeWeb(clock).Answers(Feed, () => FakeWeb.Page("<rss/>", "application/rss+xml"));

    [Fact]
    public async Task Robots_txt_counts_and_nothing_is_sent_once_the_budget_is_spent()
    {
        var meter = new UsageMeter(requestsLeft: 2, tokensLeft: 1_000);

        await Assert.ThrowsAsync<BudgetSpentException>(() => MeteredAsync(meter, async client =>
        {
            await Fetch(client);
            await Fetch(client);
        }));

        Assert.Equal([Robots, Feed], web.Visits.Select(v => v.Url));
        Assert.Equal(2, meter.Requests);
        Assert.True(meter.Spent);
    }

    [Fact]
    public async Task Retries_count_against_the_budget()
    {
        web.Answers(Feed, () => FakeWeb.Status(500));
        var meter = new UsageMeter(requestsLeft: 3, tokensLeft: 1_000);

        await Assert.ThrowsAnyAsync<Exception>(() => MeteredAsync(meter, Fetch));

        Assert.Equal(2, web.PageVisits.Count());
        Assert.True(meter.Spent);
    }

    [Fact]
    public async Task Robots_txt_is_read_again_each_day_and_its_new_rules_apply_on_day_30()
    {
        var rules = "User-agent: *\nAllow: /";
        web.Answers(Robots, () => FakeWeb.Page(rules, "text/plain"));
        var client = web.Client();
        await Fetch(client);

        rules = "User-agent: *\nDisallow: /";
        clock.Advance(TimeSpan.FromDays(30));
        var refused = await Assert.ThrowsAsync<FetchException>(() => Fetch(client));

        Assert.Equal(FetchFailure.BlockedByRobots, refused.Failure);
        Assert.Equal(2, web.Visits.Count(v => v.Url == Robots));
    }

    [Fact]
    public async Task Requests_to_one_host_are_still_a_second_apart_after_30_days()
    {
        var client = web.Client();
        clock.Advance(TimeSpan.FromDays(30));

        await Task.WhenAll(Fetch(client), Fetch(client), Fetch(client));

        var pages = web.PageVisits.ToList();
        Assert.Equal(3, pages.Count);
        Assert.All(pages.Zip(pages.Skip(1)), pair => Assert.True(pair.Second.At - pair.First.At >= TimeSpan.FromSeconds(1)));
    }

    private async Task MeteredAsync(UsageMeter meter, Func<Fonti.Infrastructure.Http.PoliteHttpClient, Task> work)
    {
        UsageMeter.Use(meter);
        await work(web.Client());
    }

    private static async Task Fetch(Fonti.Infrastructure.Http.PoliteHttpClient client)
    {
        await using var result = await client.FetchAsync(new FetchRequest(new Uri(Feed)), default);
    }
}
