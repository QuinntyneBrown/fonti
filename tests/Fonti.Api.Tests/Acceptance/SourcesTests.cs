// Acceptance Test
// Traces to: L2-055, L2-008, L2-035
// Description: the Sources screen lists sources by tab, searches by name or address, filters by type,
// topic and category, and pages by 50;
// one source shows every detail, its sample and its recent runs; a source needing attention shows
// why and its failed runs.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Api.Tests.Acceptance;

public sealed class SourcesTests : IAsyncLifetime
{
    private WebHost host = null!;
    private Browser browser = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        await host.SignInAsync(browser);
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task Each_tab_counts_its_sources_and_lists_only_them()
    {
        Seed();

        var review = await GetAsync("/api/sources?tab=review");

        var counts = review.GetProperty("counts");
        Assert.Equal((5, 2, 1, 1, 1, 1), (counts.GetProperty("all").GetInt32(), counts.GetProperty("approved").GetInt32(),
            counts.GetProperty("attention").GetInt32(), counts.GetProperty("review").GetInt32(),
            counts.GetProperty("rejected").GetInt32(), counts.GetProperty("retired").GetInt32()));
        var row = Assert.Single(review.GetProperty("rows").EnumerateArray());
        Assert.Equal("Trillium Health · prenatal classes", row.GetProperty("name").GetString());
        Assert.Equal("proposed", row.GetProperty("state").GetString());
    }

    [Fact]
    public async Task A_search_matches_names_and_addresses_and_may_match_nothing()
    {
        Seed();

        var byName = await GetAsync("/api/sources?search=PRENATAL");
        var byAddress = await GetAsync("/api/sources?search=library.example");
        var none = await GetAsync("/api/sources?search=prenatal%20yoga%20Ajax");

        Assert.Equal(["Peel Public Health · prenatal classes", "Trillium Health · prenatal classes"], Names(byName));
        Assert.Equal(["Mississauga Library · events"], Names(byAddress));
        Assert.Equal(0, none.GetProperty("matching").GetInt32());
        Assert.Empty(none.GetProperty("rows").EnumerateArray());
    }

    [Fact]
    public async Task Type_topic_and_category_filter_the_rows_and_the_counts_and_offer_only_what_the_catalog_holds()
    {
        var early = Topic.Named("Pregnancy and early years");
        var seniors = Topic.Named("Seniors programs");
        var library = Typed("Mississauga Library · events", "https://library.example/events.rss", SourceType.Rss, early, "Drop-ins and play", "Health care");
        var peel = Typed("Peel Public Health · classes", "https://peel.example/classes", SourceType.Html, early, "Prenatal classes and workshops");
        var earlyOn = Typed("EarlyON · programs", "https://earlyon.example/programs.json", SourceType.JsonApi, early, "Drop-ins and play");
        var centre = Typed("Peel Seniors Centres", "https://seniors.example/feed", SourceType.Rss, seniors, "Drop-ins and play");
        var unrun = Typed("Brampton Library · events", "https://brampton.example/feed", SourceType.Rss, early);
        peel.Approve(TermsVerdict.Allows, host.Clock.GetUtcNow());
        using (var catalog = host.Catalog.CreateDbContext())
        {
            catalog.AddRange(library, peel, earlyOn, centre, unrun);
            catalog.SaveChanges();
        }

        var rss = await GetAsync("/api/sources?type=rss");
        var drops = await GetAsync($"/api/sources?topic={early.Slug}&category=Drop-ins%20and%20play");
        var approvedPeel = await GetAsync("/api/sources?tab=approved&type=html&search=peel");
        var none = await GetAsync("/api/sources?type=csv");

        Assert.Equal(["Mississauga Library · events", "Peel Seniors Centres", "Brampton Library · events"], Names(rss));
        Assert.Equal(3, rss.GetProperty("counts").GetProperty("all").GetInt32());
        Assert.Equal(["Mississauga Library · events", "EarlyON · programs"], Names(drops));
        Assert.Equal((2, 0), (drops.GetProperty("counts").GetProperty("all").GetInt32(), drops.GetProperty("counts").GetProperty("approved").GetInt32()));
        Assert.Equal(["Peel Public Health · classes"], Names(approvedPeel));
        Assert.Equal(0, none.GetProperty("matching").GetInt32());

        var choices = rss.GetProperty("choices");
        Assert.Equal(["rss", "jsonApi", "html"], [.. choices.GetProperty("types").EnumerateArray().Select(t => t.GetString()!)]);
        Assert.Equal([early.Slug, seniors.Slug], [.. choices.GetProperty("topics").EnumerateArray().Select(t => t.GetProperty("slug").GetString()!)]);
        Assert.Equal("Seniors programs", choices.GetProperty("topics")[1].GetProperty("name").GetString());
        Assert.Equal(["Drop-ins and play", "Health care", "Prenatal classes and workshops"], [.. choices.GetProperty("categories").EnumerateArray().Select(c => c.GetString()!)]);
    }

    [Fact]
    public async Task A_type_that_does_not_exist_is_refused()
    {
        var answer = await browser.Http.GetAsync("/api/sources?type=fax");

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [Fact]
    public async Task Rows_come_50_to_a_page()
    {
        using (var catalog = host.Catalog.CreateDbContext())
        {
            catalog.AddRange(Enumerable.Range(1, 120).Select(n => Source($"Source {n}", $"https://site{n}.example/feed")));
            catalog.SaveChanges();
        }

        var third = await GetAsync("/api/sources?page=3");

        Assert.Equal((3, 3, 120), (third.GetProperty("page").GetInt32(), third.GetProperty("pages").GetInt32(), third.GetProperty("matching").GetInt32()));
        Assert.Equal(20, third.GetProperty("rows").GetArrayLength());
        Assert.Equal("Source 101", third.GetProperty("rows")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task A_row_gives_its_schedule_last_run_and_health()
    {
        Seed();

        var library = (await GetAsync("/api/sources?tab=approved")).GetProperty("rows").EnumerateArray()
            .Single(r => r.GetProperty("id").GetString() == "src_0001");

        Assert.Equal(1440, library.GetProperty("everyMinutes").GetInt32());
        Assert.Equal("succeeded", library.GetProperty("lastResult").GetString());
        Assert.Equal(12, library.GetProperty("lastCount").GetInt32());
        Assert.Equal(67, library.GetProperty("health").GetInt32());
    }

    [Fact]
    public async Task A_source_that_needs_attention_shows_why_and_is_listed_under_needs_you()
    {
        Seed();

        var page = await GetAsync("/api/sources");
        var details = await GetAsync("/api/sources/src_0002");

        var attention = Assert.Single(page.GetProperty("needAttention").EnumerateArray());
        Assert.Equal(("src_0002", "Failed 3 runs in a row", 3), (attention.GetProperty("id").GetString(),
            attention.GetProperty("attention").GetString(), attention.GetProperty("failuresInARow").GetInt32()));
        Assert.Equal("Failed 3 runs in a row", details.GetProperty("line").GetProperty("attention").GetString());
        var runs = details.GetProperty("recentRuns").EnumerateArray().ToList();
        Assert.Equal(3, runs.Count);
        Assert.All(runs, r => Assert.Equal("failed", r.GetProperty("result").GetString()));
    }

    [Fact]
    public async Task One_source_shows_its_details_sample_and_recent_runs_newest_first()
    {
        Seed();

        var details = await GetAsync("/api/sources/src_0001");

        Assert.Equal("Mississauga Library · events", details.GetProperty("line").GetProperty("name").GetString());
        Assert.Equal("https://library.example/events.rss", details.GetProperty("line").GetProperty("url").GetString());
        Assert.Equal("owner", details.GetProperty("approvedBy").GetString());
        Assert.Equal("allows", details.GetProperty("terms").GetString());
        Assert.Equal("Baby time", details.GetProperty("sample")[0].GetProperty("title").GetString());
        var runs = details.GetProperty("recentRuns").EnumerateArray().ToList();
        Assert.Equal(["succeeded", "failed", "succeeded"], runs.Select(r => r.GetProperty("result").GetString()));
        Assert.Equal(31, runs[0].GetProperty("leftOut").GetInt32());
        Assert.Equal((3, 19), (details.GetProperty("runCount").GetInt32(), details.GetProperty("eventsWritten").GetInt32()));
    }

    [Fact]
    public async Task A_source_that_does_not_exist_is_not_found()
    {
        var response = await browser.Http.GetAsync("/api/sources/src_0404");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("No source with that ID.", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
    }

    private void Seed()
    {
        var now = host.Clock.GetUtcNow();
        using var catalog = host.Catalog.CreateDbContext();
        var library = new Source("Mississauga Library · events", new Uri("https://library.example/events.rss"), SourceType.Rss)
        {
            Sample = [new SampleItem("Baby time", now.AddDays(2), "Central Library", null)],
            SampledAt = now.AddDays(-5),
        };
        library.Approve(TermsVerdict.Allows, now.AddDays(-5));
        library.Schedule(TimeSpan.FromDays(1));
        var peel = Source("Peel Public Health · prenatal classes", "https://peelhealth.example/prenatal-classes");
        peel.Approve(TermsVerdict.Allows, now.AddDays(-5));
        var trillium = Source("Trillium Health · prenatal classes", "https://trilliumhealth.example/classes");
        var show = Source("GTA Baby & Kids Show", "https://gtababyshow.example/dates");
        show.Reject("Terms forbid automated access", now.AddDays(-2));
        var york = Source("York Region · open houses", "https://york.example/open-houses");
        york.Approve(TermsVerdict.Allows, now.AddDays(-9));
        york.Retire(now.AddDays(-1));
        catalog.AddRange(library, peel, trillium, show, york);
        catalog.SaveChanges();

        for (var day = 3; day >= 1; day--)
        {
            peel.Ran(new JobRun(now.AddDays(-day), Succeeded: false));
            var failed = Run("src_0002", now.AddDays(-day));
            failed.Fail("Returned no items", 1, now.AddDays(-day).AddSeconds(12));
            catalog.Add(failed);
        }

        var first = Run("src_0001", now.AddDays(-3));
        first.Succeed(7, "a.json", 1, now.AddDays(-3).AddSeconds(35));
        var broken = Run("src_0001", now.AddDays(-2));
        broken.Fail("The feed answered 500.", 1, now.AddDays(-2).AddSeconds(3));
        var latest = Run("src_0001", now.AddHours(-2));
        latest.Succeed(12, "b.json", 1, now.AddHours(-2).AddSeconds(38), leftOut: new Dictionary<string, int> { ["no date"] = 31 });
        catalog.AddRange(first, broken, latest);
        catalog.SaveChanges();
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);

    private static List<string?> Names(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("name").GetString())];

    private static Source Source(string name, string url) => new(name, new Uri(url), SourceType.Rss);

    private static Source Typed(string name, string url, SourceType type, Topic topic, params string[] categories)
    {
        var source = new Source(name, new Uri(url), type);
        source.AddTo(topic);
        source.Wrote(categories);
        return source;
    }

    private static Run Run(string source, DateTimeOffset at) => new(RunKind.Job, source, "pregnancy-early-years", at);
}
