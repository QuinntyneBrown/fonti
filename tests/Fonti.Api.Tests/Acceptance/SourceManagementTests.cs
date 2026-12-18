// Acceptance Test
// Traces to: L2-063, L2-064, L2-065, L2-066, L2-067, L2-070, L2-072, L2-073, L2-074, L2-075
// Description: the owner marks sources one at a time or every match at once and undoes it; sources
// are scored, searched by field, filtered with "not", sorted and grouped; the overview, the
// troubleshooting queue, possible duplicates and the export answer from the same catalog.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Api.Tests.Acceptance;

public sealed class SourceManagementTests : IAsyncLifetime
{
    private WebHost host = null!;
    private Browser browser = null!;
    private string xsrf = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        xsrf = await host.SignInAsync(browser);
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task Marks_set_on_chosen_sources_show_in_the_list_and_undo_puts_them_back()
    {
        Seed();

        var (status, result) = await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0001", "src_0003" }, action = "tag", value = "Peel Region" });
        await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "favourite" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(2, result.GetProperty("changed").GetInt32());
        Assert.Equal(["Mississauga Library · events", "Trillium Health · prenatal classes"], Names(await GetAsync("/api/sources?tag=peel%20region")));
        Assert.Equal(["Mississauga Library · events"], Names(await GetAsync("/api/sources?favourite=true")));

        var (undone, _) = await PostAsync("/api/sources/undo", result.GetProperty("undo"));

        Assert.Equal(HttpStatusCode.OK, undone);
        Assert.Empty(Names(await GetAsync("/api/sources?tag=peel%20region")));
        Assert.Equal(["Mississauga Library · events"], Names(await GetAsync("/api/sources?favourite=true")));
    }

    [Fact]
    public async Task Every_source_that_matches_can_be_changed_at_once_including_other_pages()
    {
        Seed();
        using (var catalog = host.Catalog.CreateDbContext())
        {
            for (var i = 0; i < 60; i++)
            {
                catalog.Add(new Source($"Peel EarlyON centre {i}", new Uri($"https://earlyon.example/centre/{i}"), SourceType.Html));
            }

            catalog.SaveChanges();
        }

        var (_, result) = await PostAsync("/api/sources/bulk", new { query = "search=earlyon", action = "visibility", value = "private" });

        Assert.Equal(60, result.GetProperty("changed").GetInt32());
        Assert.Equal(60, (await GetAsync("/api/sources?visibility=private")).GetProperty("matching").GetInt32());
    }

    [Fact]
    public async Task An_action_that_some_sources_refuse_changes_the_others_and_says_why()
    {
        Seed();

        var (_, result) = await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0003", "src_0005" }, action = "reject", value = "Not in the GTA" });

        Assert.Equal(1, result.GetProperty("changed").GetInt32());
        var failed = Assert.Single(result.GetProperty("failed").EnumerateArray());
        Assert.Equal("src_0005", failed.GetProperty("id").GetString());
        Assert.Contains("Only a proposed or approved source can be rejected", failed.GetProperty("reason").GetString(), StringComparison.Ordinal);
        Assert.Equal("rejected", (await GetAsync("/api/sources/src_0003")).GetProperty("line").GetProperty("state").GetString());
    }

    [Fact]
    public async Task A_tag_outside_the_rule_is_refused_for_every_source()
    {
        Seed();

        var (status, problem) = await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "tag", value = "kids!" });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(Source.TagRule, problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Sources_that_ran_are_scored_and_the_others_sort_last()
    {
        Seed();

        var page = await GetAsync("/api/sources?sort=-score");

        Assert.Equal(["Mississauga Library · events", "Peel Public Health · prenatal classes"], Names(page).Take(2));
        var library = page.GetProperty("rows")[0];
        Assert.InRange(library.GetProperty("score").GetInt32(), 1, 100);
        var trillium = page.GetProperty("rows").EnumerateArray().Single(r => r.GetProperty("id").GetString() == "src_0003");
        Assert.Equal(JsonValueKind.Null, trillium.GetProperty("score").ValueKind);
    }

    [Fact]
    public async Task A_score_set_by_the_owner_replaces_the_computed_one_until_it_is_cleared()
    {
        Seed();
        var computed = (await GetAsync("/api/sources/src_0001")).GetProperty("line").GetProperty("score").GetInt32();

        var (status, details) = await PostAsync("/api/sources/src_0001/score", new { score = 95, reason = "The branch posts every drop-in" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(95, details.GetProperty("line").GetProperty("score").GetInt32());
        Assert.True(details.GetProperty("line").GetProperty("scoreSet").GetBoolean());
        Assert.Equal(computed, details.GetProperty("score").GetProperty("total").GetInt32());
        Assert.Equal("The branch posts every drop-in", details.GetProperty("scoreReason").GetString());

        var (_, cleared) = await PostAsync("/api/sources/src_0001/score", new { score = (int?)null });
        Assert.Equal(computed, cleared.GetProperty("line").GetProperty("score").GetInt32());
    }

    [Fact]
    public async Task A_search_reads_fields_phrases_and_words_to_leave_out()
    {
        Seed();
        await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0002" }, action = "note", value = "Ask about the Brampton clinic" });

        Assert.Equal(["Peel Public Health · prenatal classes"], Names(await GetAsync("/api/sources?search=note:brampton")));
        Assert.Equal(["Trillium Health · prenatal classes"], Names(await GetAsync("/api/sources?search=prenatal%20-peel")));
        Assert.Equal(["Mississauga Library · events"], Names(await GetAsync("/api/sources?search=%22library%20%C2%B7%20events%22")));
        Assert.Equal(["Mississauga Library · events"], Names(await GetAsync("/api/sources?search=domain:library.example")));

        var byNote = await GetAsync("/api/sources?search=brampton");
        Assert.Equal(["note"], byNote.GetProperty("rows")[0].GetProperty("matchedIn").EnumerateArray().Select(f => f.GetString()));

        var unclosed = await GetAsync("/api/sources?search=%22prenatal");
        Assert.True(unclosed.GetProperty("plainSearch").GetBoolean());
        Assert.Equal(2, unclosed.GetProperty("matching").GetInt32());
    }

    [Fact]
    public async Task Filters_take_several_values_and_not()
    {
        Seed();

        Assert.Equal(
            ["GTA Baby & Kids Show", "Trillium Health · prenatal classes"],
            Names(await GetAsync("/api/sources?state=proposed,rejected&sort=name")));
        Assert.Equal(
            ["GTA Baby & Kids Show", "Mississauga Library · events", "Trillium Health · prenatal classes", "York Region · open houses"],
            Names(await GetAsync("/api/sources?health=!attention&sort=name")));
        Assert.Equal(["Peel Public Health · prenatal classes"], Names(await GetAsync("/api/sources?health=attention")));
    }

    [Fact]
    public async Task Filters_that_match_nothing_say_how_many_each_alone_would_match()
    {
        Seed();

        var none = await GetAsync("/api/sources?state=retired&health=attention");

        Assert.Equal(0, none.GetProperty("matching").GetInt32());
        var alone = none.GetProperty("filterCounts");
        Assert.Equal((1, 1), (alone.GetProperty("state").GetInt32(), alone.GetProperty("health").GetInt32()));
    }

    [Fact]
    public async Task Groups_count_their_sources_and_nest_one_level()
    {
        Seed();

        var groups = await GetAsync("/api/sources/groups?group=state&then=health");

        var approved = groups.GetProperty("groups").EnumerateArray().Single(g => g.GetProperty("value").GetString() == "approved");
        Assert.Equal(2, approved.GetProperty("count").GetInt32());
        Assert.Equal(1, approved.GetProperty("attention").GetInt32());
        Assert.Equal(["attention", "working"], approved.GetProperty("groups").EnumerateArray().Select(g => g.GetProperty("value").GetString()).Order());
    }

    [Fact]
    public async Task The_overview_counts_the_catalog_and_what_changed_since_the_last_visit()
    {
        Seed();

        var overview = await GetAsync($"/api/sources/overview?since={Uri.EscapeDataString(host.Clock.GetUtcNow().AddDays(-4).ToString("O"))}");

        Assert.Equal(5, overview.GetProperty("total").GetInt32());
        Assert.Equal(1, overview.GetProperty("failing").GetInt32());
        Assert.Equal(1, overview.GetProperty("awaitingReview").GetInt32());
        Assert.Equal(5, overview.GetProperty("unknownVisibility").GetInt32());
        Assert.Equal(1, overview.GetProperty("changes").GetProperty("startedNeedingAttention").GetInt32());
        Assert.Equal(1, overview.GetProperty("changes").GetProperty("recovered").GetInt32());
    }

    [Fact]
    public async Task Each_change_since_the_last_visit_opens_the_sources_it_counts()
    {
        Seed();
        var since = Uri.EscapeDataString(host.Clock.GetUtcNow().AddDays(-4).ToString("O"));

        var found = await GetAsync($"/api/sources?changed=found&since={since}");
        var attention = await GetAsync($"/api/sources?changed=attention&since={since}");
        var recovered = await GetAsync($"/api/sources?changed=recovered&since={since}");
        var moved = await GetAsync($"/api/sources?changed=scoreMoved&since={since}");
        using var unknown = await browser.Http.GetAsync($"/api/sources?changed=renamed&since={since}");
        using var noTime = await browser.Http.GetAsync("/api/sources?changed=found");

        Assert.Equal(["Trillium Health · prenatal classes"], Names(found));
        Assert.Equal(["Peel Public Health · prenatal classes"], Names(attention));
        Assert.Equal(["Mississauga Library · events"], Names(recovered));
        Assert.Empty(Names(moved));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noTime.StatusCode);
    }

    [Fact]
    public async Task The_troubleshooting_queue_holds_flagged_sources_and_those_needing_attention_until_snoozed()
    {
        Seed();
        await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "flag", value = "Times are an hour out" });

        var queue = await GetAsync("/api/sources/troubleshoot");
        Assert.Equal(["src_0002", "src_0001"], queue.EnumerateArray().Select(s => s.GetProperty("id").GetString()));

        await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0002" }, action = "snooze", value = host.Clock.GetUtcNow().AddDays(2).ToString("O") });
        var (_, fixedOne) = await PostAsync("/api/sources/src_0001/fixed", new { });

        Assert.Empty((await GetAsync("/api/sources/troubleshoot")).EnumerateArray());
        Assert.Equal("Marked fixed", fixedOne.GetProperty("troubleshootingLog")[0].GetProperty("text").GetString());
        Assert.Equal("Times are an hour out", fixedOne.GetProperty("troubleshootingLog")[1].GetProperty("text").GetString());
    }

    [Fact]
    public async Task Sources_that_share_a_domain_are_possible_duplicates_and_keeping_one_rejects_the_rest()
    {
        Seed();
        using (var catalog = host.Catalog.CreateDbContext())
        {
            catalog.Add(new Source("Mississauga Library · kids", new Uri("https://www.library.example/kids.rss"), SourceType.Rss));
            catalog.SaveChanges();
        }

        var sets = await GetAsync("/api/sources/duplicates");
        var set = Assert.Single(sets.EnumerateArray());
        Assert.Equal("library.example", set.GetProperty("domain").GetString());

        var (_, result) = await PostAsync("/api/sources/src_0001/keep", new { others = new[] { "src_0006" } });

        Assert.Equal(1, result.GetProperty("changed").GetInt32());
        Assert.Equal("Duplicate of src_0001", (await GetAsync("/api/sources/src_0006")).GetProperty("rejectedReason").GetString());
    }

    [Fact]
    public async Task An_export_leaves_out_private_sources_and_notes_unless_asked()
    {
        Seed();
        await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "visibility", value = "private" });
        await PostAsync("/api/sources/bulk", new { ids = new[] { "src_0002" }, action = "note", value = "Call Dana" });

        var export = await GetAsync("/api/sources/export");
        var all = await GetAsync("/api/sources/export?includePrivate=true");

        Assert.Equal(1, export.GetProperty("leftOut").GetInt32());
        Assert.Equal(4, export.GetProperty("sources").GetArrayLength());
        Assert.Equal(5, all.GetProperty("sources").GetArrayLength());
        Assert.DoesNotContain("Call Dana", export.GetRawText(), StringComparison.Ordinal);
    }

    private void Seed()
    {
        var now = host.Clock.GetUtcNow();
        using var catalog = host.Catalog.CreateDbContext();
        var library = new Source("Mississauga Library · events", new Uri("https://library.example/events.rss"), SourceType.Rss) { FoundAt = now.AddDays(-10) };
        library.Approve(TermsVerdict.Allows, now.AddDays(-5));
        var peel = new Source("Peel Public Health · prenatal classes", new Uri("https://peelhealth.example/prenatal-classes"), SourceType.Rss) { FoundAt = now.AddDays(-10) };
        peel.Approve(TermsVerdict.Allows, now.AddDays(-5));
        var trillium = new Source("Trillium Health · prenatal classes", new Uri("https://trilliumhealth.example/classes"), SourceType.Rss) { FoundAt = now.AddDays(-1) };
        var show = new Source("GTA Baby & Kids Show", new Uri("https://gtababyshow.example/dates"), SourceType.Html);
        show.Reject("Terms forbid automated access", now.AddDays(-2));
        var york = new Source("York Region · open houses", new Uri("https://york.example/open-houses"), SourceType.Html);
        york.Approve(TermsVerdict.Allows, now.AddDays(-9));
        york.Retire(now.AddDays(-1));
        catalog.AddRange(library, peel, trillium, show, york);
        catalog.SaveChanges();

        for (var day = 3; day >= 1; day--)
        {
            peel.Ran(new JobRun(now.AddDays(-day), Succeeded: false));
            var failed = new Run(RunKind.Job, "src_0002", "pregnancy-early-years", now.AddDays(-day));
            failed.Fail("Returned no items", 1, now.AddDays(-day).AddSeconds(12));
            catalog.Add(failed);
        }

        var broken = new Run(RunKind.Job, "src_0001", "pregnancy-early-years", now.AddDays(-2));
        broken.Fail("The feed answered 500.", 1, now.AddDays(-2).AddSeconds(3));
        library.Ran(new JobRun(now.AddDays(-2), Succeeded: false));
        var latest = new Run(RunKind.Job, "src_0001", "pregnancy-early-years", now.AddHours(-2));
        latest.Succeed(12, "b.json", 1, now.AddHours(-2).AddSeconds(38), leftOut: new Dictionary<string, int> { ["no date"] = 4 });
        library.Ran(new JobRun(now.AddHours(-2), Succeeded: true, Items: 16, Complete: true));
        catalog.AddRange(broken, latest);
        catalog.SaveChanges();
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(string path, object? body)
    {
        using var request = WebHost.Post(path, body);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private static List<string?> Names(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("name").GetString())];
}
