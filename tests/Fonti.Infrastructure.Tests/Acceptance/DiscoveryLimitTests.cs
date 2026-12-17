// Acceptance Test
// Traces to: L2-004
// Description: once a discovery has used its requests or its time, no request of any kind is sent
// for it, whether it is a page, robots.txt, a redirect or a retry.

using Fonti.Application.Discovery;
using Fonti.Application.Fetching;
using Fonti.Application.Runs;
using Fonti.Application.Secrets;
using Fonti.Domain.Runs;
using Fonti.Infrastructure.Catalog;
using Fonti.Infrastructure.Tests.Fakes;
using Fonti.Testing;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class DiscoveryLimitTests
{
    private const string Page = "https://library.example/events";

    private readonly FakeClock clock = new();
    private readonly FakeWeb web;

    public DiscoveryLimitTests() => web = new(clock);

    [Fact]
    public async Task Robots_txt_and_redirects_count()
    {
        web.Answers(Page, () => FakeWeb.Redirect("/moved")).Answers("https://library.example/moved", () => FakeWeb.Page("Events"));

        await Fetch(new DiscoveryBudget(2, TimeSpan.FromMinutes(15), clock));

        Assert.Equal(["https://library.example/robots.txt", Page], web.Visits.Select(v => v.Url));
    }

    [Fact]
    public async Task Retries_count()
    {
        web.Answers(Page, () => FakeWeb.Status(500));

        await Fetch(new DiscoveryBudget(3, TimeSpan.FromMinutes(15), clock));

        Assert.Equal(2, web.PageVisits.Count());
    }

    [Fact]
    public async Task Nothing_is_sent_after_its_time()
    {
        web.Answers(Page, () => FakeWeb.Wait(503, TimeSpan.FromMinutes(6)));

        await Fetch(new DiscoveryBudget(200, TimeSpan.FromMinutes(5), clock));

        Assert.Single(web.PageVisits);
    }

    private async Task Fetch(DiscoveryBudget budget)
    {
        var recorder = new RunRecorder(new CatalogRunStore(new FakeCatalog()), new SecretMasker(), clock, NullLogger<RunRecorder>.Instance);
        var run = await recorder.RecordAsync(new RunSubject(RunKind.Discovery, null, "libraries"), async (scope, stopping) =>
        {
            scope.Budget = budget;
            await web.Client().FetchAsync(new FetchRequest(new Uri(Page)), stopping);
            return new RunOutcome(1);
        }, default);
        Assert.Equal("Stopped at the discovery limit.", run.Error);
        Assert.Equal(web.Visits.Count, run.Requests);
    }
}
