// Acceptance Test
// Traces to: L2-082, L2-077, L2-069, L2-070, L2-052
// Description: the owner merges one tag into another and deletes a tag through the API; a record
// that held both tags holds the one that stays once, no source, job run or campaign is lost, a
// saved view follows a merge and keeps its filter by a deleted tag, and Undo puts names back.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Testing;

namespace Fonti.Api.Tests.Acceptance;

public sealed class MergeDeleteTagsTests : IAsyncLifetime
{
    private const string Brampton = "Brampton Library · storytimes";
    private const string EarlyOn = "EarlyON Toronto · programs";
    private const string Library = "Toronto Public Library · events";
    private const string NoSuchTag = "No tag with that ID.";

    private WebHost host = null!;
    private Browser browser = null!;
    private string xsrf = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        xsrf = await host.SignInAsync(browser);
        var now = host.Clock.GetUtcNow();
        using var catalog = host.Catalog.CreateDbContext();
        catalog.Add(new Source(Brampton, new Uri("https://bramptonlibrary.example/events"), SourceType.Rss));
        catalog.Add(new Source(EarlyOn, new Uri("https://toronto.example/data/earlyon"), SourceType.Rss));
        catalog.Add(new Source(Library, new Uri("https://torontopubliclibrary.example/rss"), SourceType.Rss));
        catalog.SaveChanges();
        var run = new Run(RunKind.Job, "src_0001", "pregnancy-early-years", now.AddDays(-1));
        run.Succeed(3, "a.json", 1, now.AddDays(-1).AddSeconds(5));
        catalog.Add(run);
        catalog.Add(new Campaign(
            "gta-pregnancy-early-years", [new CampaignStep("Peel", "drop-ins", "library", "baby drop-ins Peel")], TimeSpan.FromHours(1), now.AddDays(-3), 100, 100));
        catalog.SaveChanges();
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task Merging_Drop_ins_into_Drop_in_leaves_four_records_that_each_hold_it_once()
    {
        // The design's example: Drop-ins on two records, Drop-in on three, one campaign in common.
        await SendAsync(HttpMethod.Post, "/api/tags", new { name = "Drop-in", colour = "sky", description = "No registration needed." });
        await TagAsync("source/src_0001", "Library", "Drop-ins", "Newborn");
        await TagAsync("source/src_0002", "EarlyON", "Drop-in");
        await TagAsync("source/src_0003", "Drop-in", "Library");
        await TagAsync("campaign/cmp_0001", "Peel", "Drop-ins", "Drop-in");
        await TagAsync("job/run_0001", "Library");
        var (_, either) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Either spelling", query = "tag=drop-ins,Drop-in&sort=name" });
        var (_, without) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Not the plural", query = "tag=!DROP-INS,library" });
        var dropIn = (await GetAsync("/api/tags")).EnumerateArray().Single(t => t.GetProperty("name").GetString() == "Drop-in");
        var (from, into) = ("tag_0003", dropIn.GetProperty("id").GetString()!);

        var use = await GetAsync($"/api/tags/{from}/use");
        using var noToken = WebHost.Post($"/api/tags/{from}/merge", new { into });
        var forbidden = (await browser.Http.SendAsync(noToken)).StatusCode;
        var (itself, same) = await SendAsync(HttpMethod.Post, $"/api/tags/{from}/merge", new { into = from });
        var (gone, noDestination) = await SendAsync(HttpMethod.Post, $"/api/tags/{from}/merge", new { into = "tag_0099" });
        var (missing, none) = await SendAsync(HttpMethod.Post, "/api/tags/tag_0099/merge", new { into });
        var (status, kept) = await SendAsync(HttpMethod.Post, $"/api/tags/{from}/merge", new { into });

        Assert.Equal("tag_0001", into);
        Assert.Equal([("tag_0001", 1), ("tag_0002", 1), ("tag_0004", 1), ("tag_0006", 1)], Shared(use));
        Assert.Equal([("Either spelling", false), ("Not the plural", true)], Views(use.GetProperty("views")));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden);
        Assert.Equal((HttpStatusCode.BadRequest, "Choose another tag to merge into."), (itself, Title(same)));
        Assert.Equal((HttpStatusCode.BadRequest, "The tag to merge into is no longer there."), (gone, Title(noDestination)));
        Assert.Equal((HttpStatusCode.NotFound, NoSuchTag), (missing, Title(none)));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(("tag_0001", "Drop-in", "sky", "No registration needed."), Shown(kept));
        Assert.Equal((3, 0, 1), Use(kept));
        var tags = (await GetAsync("/api/tags")).EnumerateArray().ToList();
        Assert.Equal(["Drop-in", "EarlyON", "Library", "Newborn", "Peel"], tags.Select(t => t.GetProperty("name").GetString()));
        Assert.Equal(("tag_0001", "Drop-in", "sky", "No registration needed."), Shown(tags[0]));
        Assert.Equal((3, 0, 1), Use(tags[0]));
        Assert.Equal((2, 1, 0), Use(tags[2]));
        Assert.Equal(["Library", "Drop-in", "Newborn"], Names(await GetAsync("/api/tagged/source/src_0001")));
        Assert.Equal(["EarlyON", "Drop-in"], Names(await GetAsync("/api/tagged/source/src_0002")));
        Assert.Equal(["Drop-in", "Library"], Names(await GetAsync("/api/tagged/source/src_0003")));
        Assert.Equal(["Peel", "Drop-in"], Names(await GetAsync("/api/tagged/campaign/cmp_0001")));
        Assert.Equal(["Library"], Names(await GetAsync("/api/tagged/job/run_0001")));
        var found = await GetAsync($"/api/tagged?has={into}");
        Assert.Equal((3, 0, 1, 4), (found.GetProperty("sources").GetInt32(), found.GetProperty("jobs").GetInt32(), found.GetProperty("campaigns").GetInt32(), found.GetProperty("rows").GetArrayLength()));
        Assert.Equal([Brampton, EarlyOn, Library], Rows(await GetAsync("/api/sources?tag=drop-in&sort=name")));
        Assert.Empty(Rows(await GetAsync("/api/sources?tag=drop-ins")));
        Assert.Equal("tag=Drop-in&sort=name", Query(await GetAsync("/api/views"), either));
        Assert.Equal("tag=!Drop-in,library", Query(await GetAsync("/api/views"), without));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Post, $"/api/tags/{from}/merge", new { into })).Status);
    }

    [Fact]
    public async Task Deleting_a_tag_takes_it_off_every_record_and_keeps_the_records_and_the_saved_views()
    {
        await SendAsync(HttpMethod.Post, "/api/tags", new { name = "Twins", colour = "amber", description = "Two at once." });
        await TagAsync("source/src_0001", "Library", "Peel", "Newborn");
        await TagAsync("source/src_0002", "Peel");
        await TagAsync("job/run_0001", "Peel", "Library");
        await TagAsync("campaign/cmp_0001", "Newborn", "Peel");
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "note", value = "Asked for a feed." });
        var (_, needs) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Public in Peel", query = "tag=PEEL&visibility=public" });
        var (_, leavesOut) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Outside Peel", query = "tag=!peel" });
        await SendAsync(HttpMethod.Post, "/api/views", new { name = "Libraries", query = "tag=library" });
        var (_, untagged) = await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0002" }, action = "untag", value = "peel" });
        await TagAsync("source/src_0002", "Peel");

        var unused = await GetAsync("/api/tags/tag_0001/use");
        var use = await GetAsync("/api/tags/tag_0003/use");
        using var noToken = WebHost.Post("/api/tags/tag_0003", null, method: HttpMethod.Delete);
        var forbidden = (await browser.Http.SendAsync(noToken)).StatusCode;
        var (status, lost) = await SendAsync(HttpMethod.Delete, "/api/tags/tag_0003", null);
        var (again, none) = await SendAsync(HttpMethod.Delete, "/api/tags/tag_0003", null);
        var (twins, nothing) = await SendAsync(HttpMethod.Delete, "/api/tags/tag_0001", null);

        Assert.Empty(Shared(unused));
        Assert.Equal([("tag_0002", 2), ("tag_0004", 2)], Shared(use));
        Assert.Equal([("Public in Peel", false), ("Outside Peel", true)], Views(use.GetProperty("views")));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal((2, 1, 1), Use(lost));
        Assert.Equal([("Public in Peel", false), ("Outside Peel", true)], Views(lost.GetProperty("views")));
        Assert.Equal((HttpStatusCode.NotFound, NoSuchTag), (again, Title(none)));
        Assert.Equal((HttpStatusCode.OK, (0, 0, 0)), (twins, Use(nothing)));
        var tags = (await GetAsync("/api/tags")).EnumerateArray().ToList();
        Assert.Equal(["Library", "Newborn"], tags.Select(t => t.GetProperty("name").GetString()));
        Assert.Equal([(1, 1, 0), (1, 0, 1)], tags.Select(Use));
        Assert.Equal(["Library", "Newborn"], Names(await GetAsync("/api/tagged/source/src_0001")));
        Assert.Empty(Names(await GetAsync("/api/tagged/source/src_0002")));
        Assert.Equal(["Library"], Names(await GetAsync("/api/tagged/job/run_0001")));
        Assert.Equal(["Newborn"], Names(await GetAsync("/api/tagged/campaign/cmp_0001")));
        Assert.Equal("Asked for a feed.", (await GetAsync("/api/sources/src_0001")).GetProperty("note").GetString());
        var everything = await GetAsync("/api/tagged");
        Assert.Equal((3, 1, 1), (everything.GetProperty("sources").GetInt32(), everything.GetProperty("jobs").GetInt32(), everything.GetProperty("campaigns").GetInt32()));

        // A saved view keeps its filter by the deleted tag: one that needed it finds nothing, never everything.
        var views = await GetAsync("/api/views");
        Assert.Equal("tag=PEEL&visibility=public", Query(views, needs));
        Assert.Equal("tag=!peel", Query(views, leavesOut));
        Assert.Empty(Rows(await GetAsync("/api/sources?tag=PEEL")));
        Assert.Equal(3, Rows(await GetAsync("/api/sources?tag=!peel")).Count);

        // Undo of the bulk action from before the delete puts the name back on its source alone, as a new tag.
        var (undone, _) = await SendAsync(HttpMethod.Post, "/api/sources/undo", untagged.GetProperty("undo"));
        Assert.Equal(HttpStatusCode.OK, undone);
        var back = (await GetAsync("/api/tags")).EnumerateArray().Single(t => t.GetProperty("name").GetString() == "Peel");
        Assert.Equal(("tag_0005", "Peel", "slate", null), Shown(back));
        Assert.Equal((1, 0, 0), Use(back));
        Assert.Equal(["Peel"], Names(await GetAsync("/api/tagged/source/src_0002")));
        Assert.Equal(["Library"], Names(await GetAsync("/api/tagged/job/run_0001")));
    }

    private async Task TagAsync(string record, params string[] names)
    {
        foreach (var name in names)
        {
            var (status, _) = await SendAsync(HttpMethod.Post, $"/api/tagged/{record}", new { name });
            Assert.Equal(HttpStatusCode.OK, status);
        }
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string path, object? body)
    {
        using var request = WebHost.Post(path, body, method: method);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private static string? Title(JsonElement problem) => problem.GetProperty("title").GetString();

    private static (string? Id, string? Name, string? Colour, string? Description) Shown(JsonElement tag) =>
        (tag.GetProperty("id").GetString(), tag.GetProperty("name").GetString(), tag.GetProperty("colour").GetString(), tag.GetProperty("description").GetString());

    private static (int Sources, int Jobs, int Campaigns) Use(JsonElement tag) =>
        (tag.GetProperty("sources").GetInt32(), tag.GetProperty("jobs").GetInt32(), tag.GetProperty("campaigns").GetInt32());

    private static List<(string? Id, int Records)> Shared(JsonElement use) =>
        [.. use.GetProperty("shared").EnumerateArray().Select(s => (s.GetProperty("id").GetString(), s.GetProperty("records").GetInt32()))];

    private static List<(string? Name, bool LeavesOut)> Views(JsonElement views) =>
        [.. views.EnumerateArray().Select(v => (v.GetProperty("name").GetString(), v.GetProperty("leavesOut").GetBoolean()))];

    private static string? Query(JsonElement views, JsonElement view) =>
        views.EnumerateArray().Single(v => v.GetProperty("id").GetString() == view.GetProperty("id").GetString()).GetProperty("query").GetString();

    private static List<string?> Rows(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("name").GetString())];

    private static List<string?> Names(JsonElement tags) => [.. tags.EnumerateArray().Select(t => t.GetProperty("name").GetString())];
}
