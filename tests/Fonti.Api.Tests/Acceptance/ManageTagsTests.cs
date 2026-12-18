// Acceptance Test
// Traces to: L2-078, L2-063, L2-077, L2-069, L2-052
// Description: the owner creates a tag and changes its name, colour and meaning through the API;
// a name keeps its capitals, is matched whatever they are and has up to 60 characters, by the same
// rule where a source is tagged; and a rename reaches every record and every saved view.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Application.Sources;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Api.Tests.Acceptance;

public sealed class ManageTagsTests : IAsyncLifetime
{
    private const string Peel = "Peel Public Health · prenatal classes";
    private const string Library = "Toronto Library · baby time";
    private static readonly string Sixty = "Prenatal classes at hospitals and birth centres in Peel 2027";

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
        catalog.Add(new Source(Peel, new Uri("https://peelhealth.example/prenatal-classes"), SourceType.Rss));
        catalog.Add(new Source(Library, new Uri("https://library.example/baby-time.rss"), SourceType.Rss));
        catalog.SaveChanges();
        var run = new Run(RunKind.Job, "src_0001", "pregnancy-early-years", now.AddDays(-1));
        run.Succeed(3, "a.json", 1, now.AddDays(-1).AddSeconds(5));
        catalog.Add(run);
        catalog.Add(new Campaign(
            "gta-pregnancy-early-years", [new CampaignStep("Toronto", "prenatal", "hospital", "prenatal classes Toronto")], TimeSpan.FromHours(1), now.AddDays(-3), 100, 100));
        catalog.SaveChanges();
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task A_new_tag_keeps_its_capitals_colour_and_meaning_and_is_listed_unused()
    {
        Assert.Equal(60, Sixty.Length);

        var (status, made) = await SendAsync(HttpMethod.Post, "/api/tags", new { name = "  EarlyON   centres ", colour = "spring", description = " Ontario EarlyON centres. " });
        var (longest, _) = await SendAsync(HttpMethod.Post, "/api/tags", new { name = Sixty, colour = "plum" });

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (status, longest));
        Assert.Equal(("tag_0001", "EarlyON centres", "spring", "Ontario EarlyON centres.", "owner"), Shown(made));
        Assert.Equal(host.Clock.GetUtcNow(), made.GetProperty("createdAt").GetDateTimeOffset());
        var listed = (await GetAsync("/api/tags")).EnumerateArray().ToList();
        Assert.Equal(["EarlyON centres", Sixty], listed.Select(t => t.GetProperty("name").GetString()));
        Assert.Equal((0, 0, 0), Use(listed[0]));
        Assert.Equal(JsonValueKind.Null, listed[1].GetProperty("description").ValueKind);
    }

    [Fact]
    public async Task A_name_colour_or_meaning_that_breaks_a_rule_is_refused_and_nothing_is_kept()
    {
        await SendAsync(HttpMethod.Post, "/api/tags", new { name = "EarlyON", colour = "spring" });
        using var noToken = WebHost.Post("/api/tags", new { name = "Twins", colour = "amber" });
        using var editNoToken = WebHost.Post("/api/tags/tag_0001", new { name = "Twins", colour = "amber" }, method: HttpMethod.Put);

        Assert.Equal((HttpStatusCode.BadRequest, "Use 1 to 60 letters, digits, spaces or hyphens."), await RefusalAsync(new { name = "   ", colour = "sky" }));
        Assert.Equal((HttpStatusCode.BadRequest, "Use 1 to 60 letters, digits, spaces or hyphens."), await RefusalAsync(new { name = Sixty + "8", colour = "sky" }));
        Assert.Equal((HttpStatusCode.BadRequest, "Use 1 to 60 letters, digits, spaces or hyphens."), await RefusalAsync(new { name = "no/slashes", colour = "sky" }));
        Assert.Equal((HttpStatusCode.BadRequest, "“EarlyON” already exists."), await RefusalAsync(new { name = " earlyon ", colour = "sky" }));
        Assert.Equal((HttpStatusCode.BadRequest, "Choose Spring, Sky, Amber, Plum, Clay or Slate."), await RefusalAsync(new { name = "Twins", colour = "red" }));
        Assert.Equal((HttpStatusCode.BadRequest, "Keep the meaning to 200 characters or fewer."), await RefusalAsync(new { name = "Twins", colour = "sky", description = new string('a', 201) }));
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.Http.SendAsync(noToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.Http.SendAsync(editNoToken)).StatusCode);
        Assert.Equal(["EarlyON"], (await GetAsync("/api/tags")).EnumerateArray().Select(t => t.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task A_renamed_tag_shows_on_every_record_and_in_every_saved_view_that_filters_by_it()
    {
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001", "src_0002" }, action = "tag", value = "prenatal" });
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "tag", value = "toronto" });
        await SendAsync(HttpMethod.Post, "/api/tagged/job/run_0001", new { name = "prenatal" });
        await SendAsync(HttpMethod.Post, "/api/tagged/campaign/cmp_0001", new { name = "prenatal" });
        var (_, view) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Prenatal, not Toronto", query = "tag=prenatal,!toronto&sort=name" });

        var (status, saved) = await SendAsync(HttpMethod.Put, "/api/tags/tag_0001", new { name = "Before  Birth", colour = "plum", description = "Classes and care before birth." });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(("tag_0001", "Before Birth", "plum", "Classes and care before birth.", "owner"), Shown(saved));
        Assert.Equal((2, 1, 1), Use(saved));
        Assert.Equal(["Before Birth", "toronto"], Strings((await GetAsync("/api/sources/src_0001")).GetProperty("line").GetProperty("tags")));
        Assert.Equal(["Before Birth"], Names(await GetAsync("/api/tagged/job/run_0001")));
        Assert.Equal(["Before Birth"], Names(await GetAsync("/api/tagged/campaign/cmp_0001")));
        Assert.Equal([Peel, Library], Rows(await GetAsync("/api/sources?tag=before birth&sort=name")));
        Assert.Empty(Rows(await GetAsync("/api/sources?tag=prenatal")));
        var kept = (await GetAsync("/api/views")).EnumerateArray().Single(v => v.GetProperty("id").GetString() == view.GetProperty("id").GetString());
        Assert.Equal("tag=Before%20Birth,!toronto&sort=name", kept.GetProperty("query").GetString());
        Assert.Equal([Library], Rows(await GetAsync($"/api/sources?{kept.GetProperty("query").GetString()}")));
        Assert.Equal(2, (await GetAsync("/api/tags")).GetArrayLength());
    }

    [Fact]
    public async Task A_tag_is_edited_under_its_own_name_but_not_under_another_tags()
    {
        await SendAsync(HttpMethod.Post, "/api/tags", new { name = "earlyon", colour = "slate" });
        await SendAsync(HttpMethod.Post, "/api/tags", new { name = "Twins", colour = "amber", description = "Two at once." });

        var (same, recoloured) = await SendAsync(HttpMethod.Put, "/api/tags/tag_0001", new { name = "earlyon", colour = "spring" });
        var (capitals, renamed) = await SendAsync(HttpMethod.Put, "/api/tags/tag_0001", new { name = "EarlyON", colour = "spring", description = "" });
        var (taken, refusal) = await SendAsync(HttpMethod.Put, "/api/tags/tag_0002", new { name = "EARLYON", colour = "amber" });
        var (missing, none) = await SendAsync(HttpMethod.Put, "/api/tags/tag_0099", new { name = "Triplets", colour = "amber" });

        Assert.Equal((HttpStatusCode.OK, "spring"), (same, recoloured.GetProperty("colour").GetString()));
        Assert.Equal((HttpStatusCode.OK, "EarlyON"), (capitals, renamed.GetProperty("name").GetString()));
        Assert.Equal((HttpStatusCode.BadRequest, "“EarlyON” already exists."), (taken, refusal.GetProperty("title").GetString()));
        Assert.Equal((HttpStatusCode.NotFound, "No tag with that ID."), (missing, none.GetProperty("title").GetString()));
        var twins = (await GetAsync("/api/tags")).EnumerateArray().Single(t => t.GetProperty("id").GetString() == "tag_0002");
        Assert.Equal(("tag_0002", "Twins", "amber", "Two at once.", "owner"), Shown(twins));
    }

    [Fact]
    public async Task Tagging_a_source_follows_the_same_name_rule_and_finds_tags_whatever_their_capitals()
    {
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "tag", value = " EarlyON " });
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001", "src_0002" }, action = "tag", value = "EARLYON" });
        await host.Services.GetRequiredService<ISourceStore>().ChangeAsync("src_0002", s => s.Tag(Sixty), default);
        var (tooLong, rule) = await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "tag", value = Sixty + "8" });

        Assert.Equal((HttpStatusCode.BadRequest, "Use 1 to 60 letters, digits, spaces or hyphens."), (tooLong, rule.GetProperty("title").GetString()));
        Assert.Equal(["EarlyON"], Strings((await GetAsync("/api/sources/src_0001")).GetProperty("line").GetProperty("tags")));
        Assert.Equal(["EarlyON", Sixty], Strings((await GetAsync("/api/sources/src_0002")).GetProperty("line").GetProperty("tags")));
        Assert.Equal([Peel, Library], Rows(await GetAsync("/api/sources?tag=earlyon&sort=name")));
        Assert.Equal([Peel, Library], Rows(await GetAsync("/api/sources?tag=EarlyON&sort=name")));
        Assert.Equal([Peel, Library], Rows(await GetAsync("/api/sources?search=tag:EARLY&sort=name")));
        Assert.Equal([Peel], Rows(await GetAsync("/api/sources?tag=!" + Uri.EscapeDataString(Sixty))));
        var group = (await GetAsync("/api/sources/groups?group=tag")).GetProperty("groups").EnumerateArray().First(g => g.GetProperty("count").GetInt32() == 2);
        Assert.Equal(("EarlyON", "EarlyON"), (group.GetProperty("value").GetString(), group.GetProperty("label").GetString()));
        Assert.Equal(["EarlyON", Sixty], (await GetAsync("/api/tags")).EnumerateArray().Select(t => t.GetProperty("name").GetString()));

        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0002" }, action = "untag", value = "earlyon" });

        Assert.Equal([Sixty], Strings((await GetAsync("/api/sources/src_0002")).GetProperty("line").GetProperty("tags")));
    }

    private async Task<(HttpStatusCode Status, string? Title)> RefusalAsync(object body)
    {
        var (status, problem) = await SendAsync(HttpMethod.Post, "/api/tags", body);
        return (status, problem.GetProperty("title").GetString());
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string path, object body)
    {
        using var request = WebHost.Post(path, body, method: method);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private static (string? Id, string? Name, string? Colour, string? Description, string? CreatedBy) Shown(JsonElement tag) =>
        (tag.GetProperty("id").GetString(), tag.GetProperty("name").GetString(), tag.GetProperty("colour").GetString(),
            tag.GetProperty("description").GetString(), tag.GetProperty("createdBy").GetString());

    private static (int Sources, int Jobs, int Campaigns) Use(JsonElement tag) =>
        (tag.GetProperty("sources").GetInt32(), tag.GetProperty("jobs").GetInt32(), tag.GetProperty("campaigns").GetInt32());

    private static List<string?> Rows(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("name").GetString())];

    private static List<string?> Names(JsonElement tags) => [.. tags.EnumerateArray().Select(t => t.GetProperty("name").GetString())];

    private static List<string?> Strings(JsonElement list) => [.. list.EnumerateArray().Select(t => t.GetString())];
}
