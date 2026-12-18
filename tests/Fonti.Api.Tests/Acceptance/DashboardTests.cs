// Acceptance Test
// Traces to: L2-053
// Description: the dashboard gives the number of sources in each state, the jobs running, each
// running campaign's progress, the events written today and the last 10 runs, newest first.

using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Api.Tests.Acceptance;

public sealed class DashboardTests : IAsyncLifetime
{
    private WebHost host = null!;

    public async Task InitializeAsync() => host = await WebHost.StartAsync();

    public async Task DisposeAsync() => await host.DisposeAsync();

    [Fact]
    public async Task An_empty_catalog_has_no_sources_and_no_runs()
    {
        var dashboard = await GetAsync();

        Assert.Equal(0, dashboard.GetProperty("sources").GetProperty("total").GetInt32());
        Assert.Empty(dashboard.GetProperty("lastRuns").EnumerateArray());
        Assert.Empty(dashboard.GetProperty("campaigns").EnumerateArray());
        Assert.Equal("2026-12-18", dashboard.GetProperty("today").GetString());
    }

    [Fact]
    public async Task It_counts_sources_jobs_events_and_shows_campaign_progress()
    {
        var now = host.Clock.GetUtcNow();
        using (var catalog = host.Catalog.CreateDbContext())
        {
            var approved = Source("Mississauga Library · events", 1);
            approved.Approve(TermsVerdict.Allows, now);
            var failing = Source("Peel Public Health · prenatal classes", 2);
            failing.Approve(TermsVerdict.Allows, now);
            failing.CouldNotSetUp("no adapter passed its test", now);
            catalog.AddRange(approved, failing, Source("EarlyON Peel · calendar", 3), Source("Brampton Library", 4));
            catalog.SaveChanges();

            var yesterday = Run("src_0001", now.AddDays(-1));
            yesterday.Succeed(40, "a.json", 3, now.AddDays(-1).AddMinutes(1));
            var morning = Run("src_0001", now.AddHours(-2));
            morning.Succeed(12, "b.json", 3, now.AddHours(-2).AddSeconds(38), leftOut: new Dictionary<string, int> { ["no date"] = 31 });
            var failed = Run("src_0002", now.AddHours(-1));
            failed.Fail("The page answered 500.", 1, now.AddHours(-1).AddSeconds(12));
            catalog.AddRange(yesterday, morning, failed, Run("src_0003", now.AddMinutes(-1)));
            var plan = Enumerable.Range(0, 300).Select(i => new CampaignStep("Brampton", "prenatal-classes", "Peel", $"query {i}")).ToList();
            catalog.Add(new Campaign("gta-pregnancy-early-years", plan, TimeSpan.FromHours(72), now.AddHours(-50), 20_000, 2_000_000));
            catalog.SaveChanges();
        }

        var dashboard = await GetAsync();

        var sources = dashboard.GetProperty("sources");
        Assert.Equal((4, 2, 2, 1), (sources.GetProperty("total").GetInt32(), sources.GetProperty("approved").GetInt32(),
            sources.GetProperty("awaitingReview").GetInt32(), sources.GetProperty("needAttention").GetInt32()));
        Assert.Equal(1, dashboard.GetProperty("jobsRunning").GetInt32());
        Assert.Equal(12, dashboard.GetProperty("eventsToday").GetInt32());
        var runs = dashboard.GetProperty("lastRuns").EnumerateArray().ToList();
        Assert.Equal(["running", "failed", "succeeded", "succeeded"], runs.Select(r => r.GetProperty("result").GetString()));
        Assert.Equal("EarlyON Peel · calendar", runs[0].GetProperty("name").GetString());
        Assert.Equal(31, runs[2].GetProperty("leftOut").GetInt32());
        Assert.Equal("The page answered 500.", runs[1].GetProperty("error").GetString());
        var campaign = Assert.Single(dashboard.GetProperty("campaigns").EnumerateArray());
        Assert.Equal(("cmp_0001", "Pregnancy and the early years in the GTA", 0, 300), (campaign.GetProperty("id").GetString(),
            campaign.GetProperty("name").GetString(), campaign.GetProperty("stepsDone").GetInt32(), campaign.GetProperty("steps").GetInt32()));
        Assert.StartsWith("Prenatal", campaign.GetProperty("now").GetString());
        Assert.EndsWith(" · Brampton", campaign.GetProperty("now").GetString());
    }

    [Fact]
    public async Task It_shows_the_last_10_runs()
    {
        var now = host.Clock.GetUtcNow();
        using (var catalog = host.Catalog.CreateDbContext())
        {
            for (var i = 0; i < 14; i++)
            {
                var run = Run(null, now.AddMinutes(i - 20));
                run.Succeed(1, "x.json", 1, now.AddMinutes(i - 20));
                catalog.Add(run);
            }

            catalog.SaveChanges();
        }

        var runs = (await GetAsync()).GetProperty("lastRuns").EnumerateArray().Select(r => r.GetProperty("id").GetString()).ToList();

        Assert.Equal([.. Enumerable.Range(5, 10).Reverse().Select(n => $"run_{n:0000}")], runs);
    }

    [Fact]
    public async Task An_import_among_the_last_runs_says_it_is_one()
    {
        var now = host.Clock.GetUtcNow();
        using (var catalog = host.Catalog.CreateDbContext())
        {
            catalog.Add(Source("Toronto Public Library", 1));
            var job = Run("src_0001", now.AddMinutes(-2));
            job.Succeed(3, "a.json", 1, now.AddMinutes(-2));
            var import = new Run(RunKind.Import, "src_0001", "pregnancy-early-years", now.AddMinutes(-1));
            import.Succeed(3, "a.json", 0, now.AddMinutes(-1));
            catalog.AddRange(job, import);
            catalog.SaveChanges();
        }

        var names = (await GetAsync()).GetProperty("lastRuns").EnumerateArray().Select(r => r.GetProperty("name").GetString()).ToList();

        Assert.Equal(["Import · Toronto Public Library", "Toronto Public Library"], names);
    }

    private async Task<JsonElement> GetAsync()
    {
        using var browser = host.Browser();
        await host.SignInAsync(browser);
        return await browser.Http.GetFromJsonAsync<JsonElement>("/api/dashboard");
    }

    private static Source Source(string name, int n) => new(name, new Uri($"https://site{n}.example/events"), SourceType.Rss);

    private static Run Run(string? source, DateTimeOffset at) => new(RunKind.Job, source, "pregnancy-early-years", at);
}
