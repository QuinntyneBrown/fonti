// Acceptance Test
// Traces to: L2-079, L2-077, L2-074, L2-060, L2-052
// Description: GET /api/tagged finds sources, job runs and campaigns together by the tags they
// must have and the tags to leave out, with the design's example of 14 tags and 14 records;
// narrows them by text; counts each kind before the kinds are chosen; and pages a long result
// 50 rows at a time, filtered before it is paged.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Fonti.Infrastructure.Catalog;

namespace Fonti.Api.Tests.Acceptance;

public sealed class FindByTagTests : IAsyncLifetime
{
    private const string Profile = "gta-pregnancy-early-years";
    private const string ProfileName = "Pregnancy and the early years in the GTA";

    // The tags of the design, in the order it lists them: tag_0001 is Prenatal and tag_0009 is Online.
    private static readonly (string Name, TagColour Colour)[] Tags =
    [
        ("Prenatal", TagColour.Plum), ("Toronto", TagColour.Sky), ("EarlyON", TagColour.Spring), ("Newborn", TagColour.Amber),
        ("Postpartum", TagColour.Clay), ("Free", TagColour.Spring), ("Drop-in", TagColour.Slate), ("Drop-ins", TagColour.Slate),
        ("Online", TagColour.Sky), ("Library", TagColour.Amber), ("Peel", TagColour.Clay), ("Breastfeeding", TagColour.Plum),
        ("For fathers", TagColour.Slate), ("Twins", TagColour.Amber),
    ];

    private const string Prenatal = "tag_0001";
    private const string Toronto = "tag_0002";
    private const string Online = "tag_0009";
    private const string Library = "tag_0010";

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
    public async Task The_design_example_finds_five_records_then_three_then_eight()
    {
        Seed();
        var both = await GetAsync($"/api/tagged?has={Prenatal},{Toronto}");
        var withoutOnline = await GetAsync($"/api/tagged?has={Prenatal},{Toronto}&not={Online}");
        var any = await GetAsync($"/api/tagged?has={Prenatal},{Toronto}&not={Online}&match=any");

        Assert.Equal((2, 2, 1, 5), Counts(both));
        Assert.Equal(
            ["Mount Sinai prenatal classes", "Toronto Public Health", "Mount Sinai prenatal classes", "Toronto Public Health", ProfileName],
            Titles(both));
        Assert.Equal(["source", "source", "job", "job", "campaign"], Rows(both).Select(r => r.GetProperty("kind").GetString()));
        Assert.Equal((1, 1, 1, 3), Counts(withoutOnline));
        Assert.Equal(["src_0001", "run_0001", "cmp_0001"], Ids(withoutOnline));
        Assert.Equal((4, 3, 1, 8), Counts(any));
        Assert.Equal(8, Ids(any).Distinct().Count());
        Assert.False(both.GetProperty("empty").GetBoolean());
    }

    [Fact]
    public async Task No_tags_find_everything_and_a_left_out_tag_alone_leaves_out_its_records()
    {
        Seed();
        using (var catalog = host.Catalog.CreateDbContext())
        {
            catalog.Add(new Source("Untagged open houses", new Uri("https://york.example/open-houses"), SourceType.Html));
            catalog.SaveChanges();
        }

        var everything = await GetAsync("/api/tagged");
        var notOnline = await GetAsync($"/api/tagged?not={Online}");
        var neither = await GetAsync($"/api/tagged?not={Online},{Toronto}&match=any");

        Assert.Equal((8, 4, 3, 15), Counts(everything));
        Assert.Contains("Untagged open houses", Titles(everything));
        Assert.Equal((6, 3, 2, 11), Counts(notOnline));
        Assert.DoesNotContain("src_0002", Ids(notOnline));
        Assert.Equal((3, 1, 1, 5), Counts(neither));
        Assert.Empty(Rows(everything).Single(r => r.GetProperty("title").GetString() == "Untagged open houses").GetProperty("tags").EnumerateArray());
    }

    [Fact]
    public async Task Text_finds_titles_and_tag_names_and_each_kind_keeps_its_total_when_it_is_left_out()
    {
        Seed();
        var peel = await GetAsync("/api/tagged?search=%20PEEL%20");
        var sourcesOnly = await GetAsync($"/api/tagged?has={Prenatal}&search=sinai&kinds=source");
        var campaigns = await GetAsync("/api/tagged?search=early%20years&kinds=campaign,job");

        // Peel is in two titles and is a tag on four records: each record shows once.
        Assert.Equal((2, 1, 1, 4), Counts(peel));
        Assert.Equal(["src_0005", "src_0004", "run_0004", "cmp_0003"], Ids(peel));
        Assert.Equal((1, 1, 0, 1), Counts(sourcesOnly));
        Assert.Equal(["src_0002"], Ids(sourcesOnly));
        Assert.Equal((0, 0, 3, 3), Counts(campaigns));
    }

    [Fact]
    public async Task A_row_shows_what_its_kind_shows_with_its_tags_in_order()
    {
        Seed();
        var rows = Rows(await GetAsync($"/api/tagged?has={Prenatal},{Toronto}")).ToDictionary(r => r.GetProperty("id").GetString()!);

        var sinai = rows["src_0002"];
        Assert.Equal(("proposed", "https://sinaihealth.example/patient-education", true),
            (sinai.GetProperty("status").GetString(), sinai.GetProperty("context").GetString(), sinai.GetProperty("private").GetBoolean()));
        Assert.Equal(["Prenatal", "Toronto", "Online"], sinai.GetProperty("tags").EnumerateArray().Select(t => t.GetProperty("name").GetString()));
        Assert.Equal(("tag_0001", "plum"), (sinai.GetProperty("tags")[0].GetProperty("id").GetString(), sinai.GetProperty("tags")[0].GetProperty("colour").GetString()));
        Assert.False(rows["src_0001"].GetProperty("private").GetBoolean());
        var failed = rows["run_0002"];
        Assert.Equal(("failed", "HTTP 403 Forbidden", 0, host.Clock.GetUtcNow().AddMinutes(-20)),
            (failed.GetProperty("status").GetString(), failed.GetProperty("context").GetString(), failed.GetProperty("count").GetInt32(), failed.GetProperty("at").GetDateTimeOffset()));
        Assert.Equal(("succeeded", 14), (rows["run_0001"].GetProperty("status").GetString(), rows["run_0001"].GetProperty("count").GetInt32()));
        var campaign = rows["cmp_0001"];
        Assert.Equal(("running", "Campaign 1", host.Clock.GetUtcNow().AddDays(-3)),
            (campaign.GetProperty("status").GetString(), campaign.GetProperty("context").GetString(), campaign.GetProperty("at").GetDateTimeOffset()));
    }

    [Fact]
    public async Task A_long_result_is_filtered_then_paged_fifty_rows_at_a_time_across_the_kinds()
    {
        Seed();
        using (var catalog = host.Catalog.CreateDbContext())
        {
            var bulk = new Tag("Bulk", host.Clock.GetUtcNow());
            catalog.Add(bulk);
            for (var i = 1; i <= 120; i++)
            {
                catalog.Add(new Source($"Centre {i:000}", new Uri($"https://centre{i}.example/"), SourceType.Rss));
                catalog.Add(new Run(RunKind.Job, "src_0008", null, host.Clock.GetUtcNow().AddMinutes(i)));
                // Every second source and the last thirty runs hold the tag: 60 sources and 30 jobs.
                if (i % 2 == 0)
                {
                    catalog.Add(new TagAssignment(RecordKind.Source, $"src_{i + 7:0000}", bulk, 0));
                }

                if (i > 90)
                {
                    catalog.Add(new TagAssignment(RecordKind.Job, $"run_{i + 5:0000}", bulk, 0));
                }
            }

            catalog.SaveChanges();
        }

        var first = await GetAsync("/api/tagged?has=tag_0015");
        var second = await GetAsync("/api/tagged?has=tag_0015&page=2");
        var jobsOnly = await GetAsync("/api/tagged?has=tag_0015&kinds=job&page=9");
        var everything = await GetAsync("/api/tagged?page=3");

        Assert.Equal((60, 30, 0, 90), Counts(first));
        Assert.Equal((1, 2, 50), (first.GetProperty("page").GetInt32(), first.GetProperty("pages").GetInt32(), Rows(first).Count));
        Assert.Equal(["Centre 002", "Centre 004"], Titles(first).Take(2));
        Assert.Equal("Centre 100", Titles(first)[^1]);
        // Page two: the last ten sources by name, then the thirty jobs from the newest.
        Assert.Equal(40, Rows(second).Count);
        Assert.Equal(("Centre 102", "Centre 120", "run_0125", "run_0096"), (Titles(second)[0], Titles(second)[9], Ids(second)[10], Ids(second)[^1]));
        Assert.Equal((60, 30, 0, 30), Counts(jobsOnly));
        Assert.Equal((1, 1, 30), (jobsOnly.GetProperty("page").GetInt32(), jobsOnly.GetProperty("pages").GetInt32(), Rows(jobsOnly).Count));
        // 127 sources, then 124 jobs: rows 101 to 150 are the last 27 sources and the 23 newest jobs.
        Assert.Equal((127, 124, 3, 254), Counts(everything));
        Assert.Equal((6, 27, 23), (everything.GetProperty("pages").GetInt32(), Kinds(everything, "source"), Kinds(everything, "job")));
    }

    [Fact]
    public async Task A_search_that_breaks_a_rule_is_refused_and_a_stranger_sees_nothing()
    {
        Seed();
        using var stranger = host.Browser();

        Assert.Equal((HttpStatusCode.BadRequest, "No tag with that ID."), await RefusedAsync("/api/tagged?has=tag_0099"));
        Assert.Equal((HttpStatusCode.BadRequest, "No tag with that ID."), await RefusedAsync("/api/tagged?not=prenatal"));
        Assert.Equal((HttpStatusCode.BadRequest, "A tag can be needed or left out, not both."), await RefusedAsync($"/api/tagged?has={Prenatal}&not={Prenatal}"));
        Assert.Equal((HttpStatusCode.BadRequest, "Match is all or any."), await RefusedAsync("/api/tagged?match=some"));
        Assert.Equal((HttpStatusCode.BadRequest, "A record type is source, job or campaign."), await RefusedAsync("/api/tagged?kinds=source,topic"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.Http.GetAsync("/api/tagged")).StatusCode);
        // Nothing holds both Prenatal and Library, which is not an error.
        var none = await GetAsync($"/api/tagged?has={Prenatal},{Library}");
        Assert.Equal(((0, 0, 0, 0), false), (Counts(none), none.GetProperty("empty").GetBoolean()));
    }

    [Fact]
    public async Task A_catalog_with_no_record_says_that_it_is_empty()
    {
        var nothing = await GetAsync("/api/tagged?search=prenatal");

        Assert.Equal((0, 0, 0, 0), Counts(nothing));
        Assert.True(nothing.GetProperty("empty").GetBoolean());
        Assert.Equal((1, 1, 0), (nothing.GetProperty("page").GetInt32(), nothing.GetProperty("pages").GetInt32(), Rows(nothing).Count));
    }

    /// <summary>The design's 14 records: 7 sources, 4 job runs and 3 campaigns.</summary>
    private void Seed()
    {
        var now = host.Clock.GetUtcNow();
        using var catalog = host.Catalog.CreateDbContext();
        var tags = Tags.Select(t => new Tag(t.Name, now, t.Colour)).ToList();
        catalog.AddRange(tags);
        (string Name, string Url, string Tags)[] sources =
        [
            ("Toronto Public Health", "https://toronto.example/health/prenatal", "Prenatal Toronto Free"),
            ("Mount Sinai prenatal classes", "https://sinaihealth.example/patient-education", "Prenatal Toronto Online"),
            ("EarlyON Toronto programs", "https://toronto.example/data/earlyon", "EarlyON Toronto Drop-in Free Newborn"),
            ("Peel Public Health prenatal classes", "https://peelregion.example/health", "Prenatal Peel Free"),
            ("Brampton Library storytimes", "https://bramptonlibrary.example/events", "Library Peel Drop-ins Newborn"),
            ("La Leche League Canada online meetings", "https://lllc.example/meetings", "Breastfeeding Online Postpartum"),
            ("Toronto Public Library Events", "https://torontopubliclibrary.example/rss", "Library Toronto Drop-in Free"),
        ];
        foreach (var (name, url, held) in sources)
        {
            var source = new Source(name, new Uri(url), SourceType.Rss);
            if (name.StartsWith("Mount Sinai", StringComparison.Ordinal))
            {
                source.SetVisibility(Visibility.Private);
            }

            catalog.Add(source);
        }

        var health = new Run(RunKind.Job, "src_0001", null, now.AddHours(-2));
        health.Succeed(14, "health.json", 3, now.AddHours(-2).AddSeconds(9));
        var sinai = new Run(RunKind.Job, "src_0002", null, now.AddMinutes(-20));
        sinai.Fail("HTTP 403 Forbidden", 1, now.AddMinutes(-19));
        var earlyOn = new Run(RunKind.Job, "src_0003", null, now.AddHours(-1));
        earlyOn.Succeed(506, "earlyon.json", 12, now.AddHours(-1).AddSeconds(40));
        var peel = new Run(RunKind.Job, "src_0004", null, now.AddHours(-3));
        peel.Succeed(12, "peel.json", 2, now.AddHours(-3).AddSeconds(5));
        // Jobs show from the newest: Sinai's, then EarlyON's, Toronto Public Health's and Peel's.
        catalog.AddRange(health, sinai, earlyOn, peel);
        // A discovery run is not a job, so it is never found.
        catalog.Add(new Run(RunKind.Discovery, null, Profile, now.AddDays(-1)));
        for (var i = 3; i >= 1; i--)
        {
            catalog.Add(new Campaign(Profile, [new CampaignStep("Toronto", "prenatal", "hospital", "prenatal classes Toronto")], TimeSpan.FromHours(1), now.AddDays(-i), 100, 100));
        }

        catalog.SaveChanges();
        var records = sources.Select((s, i) => (RecordKind.Source, $"src_{i + 1:0000}", s.Tags)).Concat(
        [
            (RecordKind.Job, "run_0001", "Prenatal Toronto"), (RecordKind.Job, "run_0002", "Prenatal Toronto Online"),
            (RecordKind.Job, "run_0003", "EarlyON Toronto"), (RecordKind.Job, "run_0004", "Prenatal Peel"),
            (RecordKind.Campaign, "cmp_0001", "Prenatal Toronto Free"), (RecordKind.Campaign, "cmp_0002", "Postpartum Breastfeeding Newborn Online"),
            (RecordKind.Campaign, "cmp_0003", "Peel Drop-ins Drop-in"),
        ]);
        foreach (var (kind, id, held) in records)
        {
            catalog.AddRange(held.Split(' ').Select((name, position) => new TagAssignment(kind, id, tags.Single(t => t.Name == name), position)));
        }

        catalog.SaveChanges();
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);

    private async Task<(HttpStatusCode Status, string? Title)> RefusedAsync(string path)
    {
        using var response = await browser.Http.GetAsync(path);
        return (response.StatusCode, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
    }

    private static (int Sources, int Jobs, int Campaigns, int Matching) Counts(JsonElement page) =>
        (page.GetProperty("sources").GetInt32(), page.GetProperty("jobs").GetInt32(), page.GetProperty("campaigns").GetInt32(), page.GetProperty("matching").GetInt32());

    private static List<JsonElement> Rows(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray()];

    private static List<string?> Titles(JsonElement page) => [.. Rows(page).Select(r => r.GetProperty("title").GetString())];

    private static List<string?> Ids(JsonElement page) => [.. Rows(page).Select(r => r.GetProperty("id").GetString())];

    private static int Kinds(JsonElement page, string kind) => Rows(page).Count(r => r.GetProperty("kind").GetString() == kind);
}
