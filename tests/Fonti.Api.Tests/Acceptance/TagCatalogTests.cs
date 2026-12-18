// Acceptance Test
// Traces to: L2-077, L2-080, L2-052, L2-063, L2-065, L2-066, L2-067, L2-069, L2-070, L2-071, L2-074
// Description: sources tagged before shared tags are still found, filtered, grouped, kept in
// saved views and undone by their tags; every way of tagging a source uses one tag; and a tag on
// a job run or a campaign marks that record alone.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Application.Sources;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.Catalog;
using Fonti.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Api.Tests.Acceptance;

public sealed class TagCatalogTests : IAsyncLifetime
{
    private const string Peel = "Peel Public Health · prenatal classes";
    private const string Library = "Toronto Library · baby time";
    private const string York = "York Region · open houses";

    private WebHost host = null!;
    private Browser browser = null!;
    private string xsrf = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        xsrf = await host.SignInAsync(browser);
        await SeedFromBeforeAsync();
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task Sources_tagged_before_are_searched_filtered_and_grouped_by_their_tags()
    {
        Assert.Equal([Peel, Library], Names(await GetAsync("/api/sources?search=tag:prenatal")));
        Assert.Equal([Peel], Names(await GetAsync("/api/sources?tag=toronto")));
        Assert.Equal([York], Names(await GetAsync("/api/sources?tag=!prenatal")));
        var groups = (await GetAsync("/api/sources/groups?group=tag")).GetProperty("groups").EnumerateArray()
            .ToDictionary(g => g.GetProperty("value").GetString()!, g => g.GetProperty("count").GetInt32());
        Assert.Equal((2, 1), (groups["prenatal"], groups["toronto"]));
        Assert.Equal(["prenatal", "toronto"], Strings((await GetAsync("/api/sources/src_0001")).GetProperty("line").GetProperty("tags")));
    }

    [Fact]
    public async Task A_saved_view_by_tag_shows_the_sources_tagged_before()
    {
        var (created, view) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Prenatal", query = "tag=prenatal&sort=name" });

        Assert.Equal(HttpStatusCode.Created, created);
        Assert.Equal([Peel, Library], Names(await GetAsync($"/api/sources?{view.GetProperty("query").GetString()}")));
    }

    [Fact]
    public async Task Undo_puts_back_the_tags_a_bulk_action_removed_in_their_order()
    {
        var (_, result) = await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { query = "tag=prenatal", action = "untag", value = "Prenatal" });

        Assert.Equal(2, result.GetProperty("changed").GetInt32());
        Assert.Empty(Names(await GetAsync("/api/sources?tag=prenatal")));
        Assert.Equal(["toronto"], Strings((await GetAsync("/api/sources/src_0001")).GetProperty("line").GetProperty("tags")));

        await SendAsync(HttpMethod.Post, "/api/sources/undo", result.GetProperty("undo"));

        Assert.Equal([Peel, Library], Names(await GetAsync("/api/sources?tag=prenatal")));
        Assert.Equal(["prenatal", "toronto"], Strings((await GetAsync("/api/sources/src_0001")).GetProperty("line").GetProperty("tags")));
        Assert.Equal(2, (await GetAsync("/api/tags")).GetArrayLength());
    }

    [Fact]
    public async Task The_other_marks_of_a_source_tagged_before_are_unchanged()
    {
        var peel = await GetAsync("/api/sources/src_0001");

        Assert.Equal("private", peel.GetProperty("line").GetProperty("visibility").GetString());
        Assert.Equal("Ask about the winter schedule", peel.GetProperty("note").GetString());
        Assert.Equal([Peel], Names(await GetAsync("/api/sources?visibility=private")));
    }

    [Fact]
    public async Task Every_way_of_tagging_a_source_assigns_the_same_tag()
    {
        // The drawer, a bulk action and a drop on a tag all send the bulk action; fonti source changes the source through the store.
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0003" }, action = "tag", value = " Toronto " });
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { query = "search=library", action = "tag", value = "TORONTO" });
        await host.Services.GetRequiredService<ISourceStore>().ChangeAsync("src_0001", s => s.Tag("toronto"), default);
        var (again, _) = await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0003" }, action = "tag", value = "toronto" });

        Assert.Equal(HttpStatusCode.OK, again);
        var tags = (await GetAsync("/api/tags")).EnumerateArray().ToList();
        Assert.Equal(["prenatal", "toronto"], tags.Select(t => t.GetProperty("name").GetString()));
        Assert.Equal(("tag_0002", 3, 0, 0), Use(tags[1]));
        Assert.Equal(["tag_0002"], Ids(await GetAsync("/api/tagged/source/src_0003")));
        Assert.Equal([Peel, Library, York], Names(await GetAsync("/api/sources?tag=toronto")));

        // Edit tags in Find by tag sends the record's own route (L2-080). Sent twice, it makes one tag, and the source shows it.
        await SendAsync(HttpMethod.Post, "/api/tagged/source/src_0003", new { name = "Evening" });
        var (twice, _) = await SendAsync(HttpMethod.Post, "/api/tagged/source/src_0003", new { name = " evening " });

        Assert.Equal(HttpStatusCode.OK, twice);
        var evening = Assert.Single((await GetAsync("/api/tags")).EnumerateArray(), t => string.Equals(t.GetProperty("name").GetString(), "evening", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(("tag_0003", 1, 0, 0), Use(evening));
        Assert.Equal(["toronto", "Evening"], Strings((await GetAsync("/api/sources/src_0003")).GetProperty("line").GetProperty("tags")));
    }

    [Fact]
    public async Task A_tag_that_no_source_holds_any_more_stays_in_the_catalog()
    {
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "untag", value = "toronto" });

        var toronto = (await GetAsync("/api/tags")).EnumerateArray().Single(t => t.GetProperty("name").GetString() == "toronto");

        Assert.Equal(("tag_0002", 0, 0, 0), Use(toronto));
        Assert.Equal(("slate", "owner", JsonValueKind.Null, JsonValueKind.Null),
            (toronto.GetProperty("colour").GetString(), toronto.GetProperty("createdBy").GetString(), toronto.GetProperty("createdAt").ValueKind, toronto.GetProperty("description").ValueKind));
    }

    [Fact]
    public async Task A_tag_on_a_job_run_marks_that_run_alone()
    {
        var (status, tagged) = await SendAsync(HttpMethod.Post, "/api/tagged/job/run_0001", new { name = " Prenatal " });
        await SendAsync(HttpMethod.Post, "/api/tagged/job/run_0001", new { name = "needs a look" });
        await SendAsync(HttpMethod.Post, "/api/tagged/job/run_0001", new { name = "PRENATAL" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(["tag_0001"], Ids(tagged));
        Assert.Equal(["prenatal", "needs a look"], (await GetAsync("/api/tagged/job/run_0001")).EnumerateArray().Select(t => t.GetProperty("name").GetString()));
        Assert.Empty(Ids(await GetAsync("/api/tagged/job/run_0002")));
        Assert.Empty(Ids(await GetAsync("/api/tagged/source/src_0003")));
        Assert.Empty(Ids(await GetAsync("/api/tagged/campaign/cmp_0001")));
        Assert.Equal([Peel, Library], Names(await GetAsync("/api/sources?tag=prenatal")));
        var tags = (await GetAsync("/api/tags")).EnumerateArray().ToDictionary(t => t.GetProperty("name").GetString()!, Use);
        Assert.Equal(("tag_0001", 2, 1, 0), tags["prenatal"]);
        Assert.Equal(("tag_0003", 0, 1, 0), tags["needs a look"]);
        Assert.Equal(host.Clock.GetUtcNow(), (await GetAsync("/api/tags")).EnumerateArray().Single(t => t.GetProperty("id").GetString() == "tag_0003").GetProperty("createdAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task A_tag_on_a_campaign_marks_that_campaign_alone_and_can_be_removed()
    {
        await SendAsync(HttpMethod.Post, "/api/tagged/campaign/cmp_0001", new { name = "toronto" });

        Assert.Equal(["tag_0002"], Ids(await GetAsync("/api/tagged/campaign/cmp_0001")));
        Assert.Empty(Ids(await GetAsync("/api/tagged/job/run_0001")));
        Assert.Equal(["tag_0001"], Ids(await GetAsync("/api/tagged/source/src_0002")));

        var (status, left) = await SendAsync(HttpMethod.Delete, "/api/tagged/campaign/cmp_0001/tag_0002", null);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Empty(Ids(left));
        Assert.Equal(["tag_0001", "tag_0002"], Ids(await GetAsync("/api/tagged/source/src_0001")));
    }

    [Fact]
    public async Task A_name_a_record_or_a_twenty_first_tag_that_breaks_a_rule_is_refused()
    {
        var (badName, rule) = await SendAsync(HttpMethod.Post, "/api/tagged/job/run_0001", new { name = "no/slashes" });
        var (noRun, missing) = await SendAsync(HttpMethod.Post, "/api/tagged/job/run_0099", new { name = "prenatal" });
        var (noCampaign, _) = await SendAsync(HttpMethod.Post, "/api/tagged/campaign/src_0001", new { name = "prenatal" });
        var (noKind, _) = await SendAsync(HttpMethod.Post, "/api/tagged/topic/src_0001", new { name = "prenatal" });
        for (var i = 1; i <= 20; i++)
        {
            await SendAsync(HttpMethod.Post, "/api/tagged/campaign/cmp_0001", new { name = $"tag {i}" });
        }

        var (tooMany, limit) = await SendAsync(HttpMethod.Post, "/api/tagged/campaign/cmp_0001", new { name = "one more" });
        var (held, _) = await SendAsync(HttpMethod.Post, "/api/tagged/campaign/cmp_0001", new { name = "Tag 20" });

        Assert.Equal((HttpStatusCode.BadRequest, "Use 1 to 60 letters, digits, spaces or hyphens."), (badName, rule.GetProperty("title").GetString()));
        Assert.Equal((HttpStatusCode.NotFound, "No job with that ID."), (noRun, missing.GetProperty("title").GetString()));
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (noCampaign, noKind));
        Assert.Equal((HttpStatusCode.BadRequest, "A record can have at most 20 tags."), (tooMany, limit.GetProperty("title").GetString()));
        Assert.Equal(HttpStatusCode.OK, held);
        Assert.Equal(20, (await GetAsync("/api/tagged/campaign/cmp_0001")).GetArrayLength());
        Assert.DoesNotContain("one more", (await GetAsync("/api/tags")).EnumerateArray().Select(t => t.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task Tags_are_read_and_changed_only_by_the_signed_in_owner()
    {
        using var stranger = host.Browser();
        using var noToken = WebHost.Post("/api/tagged/job/run_0001", new { name = "prenatal" });

        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.Http.GetAsync("/api/tags")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.Http.GetAsync("/api/tagged/source/src_0001")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.Http.SendAsync(noToken)).StatusCode);
        Assert.Empty(Ids(await GetAsync("/api/tagged/job/run_0001")));
    }

    /// <summary>A catalog as the version before shared tags left it, opened by this one.</summary>
    private async Task SeedFromBeforeAsync()
    {
        var now = host.Clock.GetUtcNow();
        using (var catalog = host.Catalog.CreateDbContext())
        {
            var peel = catalog.AddTagged(new Source(Peel, new Uri("https://peelhealth.example/prenatal-classes"), SourceType.Rss), "prenatal", "toronto");
            peel.SetVisibility(Visibility.Private);
            peel.WriteNote("Ask about the winter schedule", now);
            catalog.AddTagged(new Source(Library, new Uri("https://library.example/baby-time.rss"), SourceType.Rss), "prenatal");
            catalog.Add(new Source(York, new Uri("https://york.example/open-houses"), SourceType.Html));
            catalog.SaveChanges();
            var first = new Run(RunKind.Job, "src_0003", "pregnancy-early-years", now.AddDays(-2));
            first.Succeed(3, "a.json", 1, now.AddDays(-2).AddSeconds(5));
            catalog.Add(first);
            catalog.SaveChanges();
            var second = new Run(RunKind.Job, "src_0003", "pregnancy-early-years", now.AddDays(-1));
            second.Succeed(4, "b.json", 1, now.AddDays(-1).AddSeconds(5));
            catalog.Add(second);
            catalog.Add(new Campaign(
                "gta-pregnancy-early-years", [new CampaignStep("Toronto", "prenatal", "hospital", "prenatal classes Toronto")], TimeSpan.FromHours(1), now.AddDays(-3), 100, 100));
            catalog.SaveChanges();
        }

        await new CatalogMigrator(host.Catalog.Database, [new SourceTagUpgrade(host.Catalog)]).MigrateAsync(CancellationToken.None);
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string path, object? body)
    {
        using var request = WebHost.Post(path, body ?? new { }, method: method);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private static List<string?> Names(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("name").GetString())];

    private static List<string?> Strings(JsonElement list) => [.. list.EnumerateArray().Select(t => t.GetString())];

    private static List<string?> Ids(JsonElement tags) => [.. tags.EnumerateArray().Select(t => t.GetProperty("id").GetString())];

    private static (string? Id, int Sources, int Jobs, int Campaigns) Use(JsonElement tag) =>
        (tag.GetProperty("id").GetString(), tag.GetProperty("sources").GetInt32(), tag.GetProperty("jobs").GetInt32(), tag.GetProperty("campaigns").GetInt32());
}
