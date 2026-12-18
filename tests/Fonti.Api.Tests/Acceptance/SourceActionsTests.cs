// Acceptance Test
// Traces to: L2-055, L2-009, L2-013, L2-014, L2-018, L2-025
// Description: the source drawer approves with a terms verdict, rejects with a reason, retires,
// schedules, records a fixture, tests an adapter and generates one, step by step.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Domain.Sources;

namespace Fonti.Api.Tests.Acceptance;

public sealed class SourceActionsTests : IAsyncLifetime
{
    private const string Feed = "https://library.example/events.rss";
    private const string Page = "https://halton.example/clinics";

    private const string Rss = """
        <rss version="2.0"><channel><title>Library</title>
        <item><guid>e1</guid><title>Baby time</title><pubDate>Mon, 21 Dec 2026 10:00:00 GMT</pubDate></item>
        <item><guid>e2</guid><title>Toddler songs</title><pubDate>Tue, 22 Dec 2026 10:00:00 GMT</pubDate></item>
        </channel></rss>
        """;

    private const string Code = """
        using System.Runtime.CompilerServices;
        using AngleSharp.Html.Parser;
        using Fonti.Adapters;
        using Fonti.Application.Adapters;
        using Fonti.Application.Fetching;
        using Fonti.Domain.Sources;

        public sealed class HaltonClinics : IAdapter
        {
            public AdapterInfo Describe() => new("generated", "1.0.0", [SourceType.Html], []);

            public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
            {
                await using var page = await context.Http.FetchAsync(new FetchRequest(context.Url), cancellationToken);
                var document = await new HtmlParser().ParseDocumentAsync(page.Body, cancellationToken);
                foreach (var element in document.QuerySelectorAll("li.clinic"))
                {
                    yield return new SourceItem(element.Id!) { Title = element.TextContent.Trim() };
                }
            }
        }
        """;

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
    public async Task Approving_records_the_verdict_and_lets_the_source_run()
    {
        Add(Proposed());

        var (status, details) = await PostAsync("/api/sources/src_0001/approve", new { terms = "silent" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("approved", details.GetProperty("line").GetProperty("state").GetString());
        Assert.Equal("silent", details.GetProperty("terms").GetString());
        Assert.Equal("owner", details.GetProperty("approvedBy").GetString());
    }

    [Fact]
    public async Task Terms_that_forbid_automated_access_keep_a_source_from_being_approved()
    {
        Add(Proposed());

        var (status, problem) = await PostAsync("/api/sources/src_0001/approve", new { terms = "forbids" });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Contains("forbid", problem.GetProperty("title").GetString(), StringComparison.OrdinalIgnoreCase);
        var (_, details) = await GetAsync("/api/sources/src_0001");
        Assert.Equal("proposed", details.GetProperty("line").GetProperty("state").GetString());
        Assert.Equal("forbids", details.GetProperty("terms").GetString());
    }

    [Fact]
    public async Task Rejecting_needs_a_reason_and_keeps_it()
    {
        Add(Proposed());

        var (blank, problem) = await PostAsync("/api/sources/src_0001/reject", new { reason = "  " });
        var (status, details) = await PostAsync("/api/sources/src_0001/reject", new { reason = "Outside the GTA" });

        Assert.Equal(HttpStatusCode.BadRequest, blank);
        Assert.Equal("Give a reason for rejecting this source.", problem.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("rejected", details.GetProperty("line").GetProperty("state").GetString());
        Assert.Equal("Outside the GTA", details.GetProperty("rejectedReason").GetString());
    }

    [Fact]
    public async Task Retiring_stops_an_approved_source_and_only_an_approved_one()
    {
        Add(Proposed(), Approved());

        var (proposed, _) = await PostAsync("/api/sources/src_0001/retire", null);
        var (status, details) = await PostAsync("/api/sources/src_0002/retire", null);

        Assert.Equal(HttpStatusCode.BadRequest, proposed);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("retired", details.GetProperty("line").GetProperty("state").GetString());
    }

    [Fact]
    public async Task A_schedule_must_be_15_minutes_or_more()
    {
        Add(Approved());

        var (tooOften, problem) = await PostAsync("/api/sources/src_0001/schedule", new { every = "5m" });
        var (status, details) = await PostAsync("/api/sources/src_0001/schedule", new { every = "6h" });

        Assert.Equal(HttpStatusCode.BadRequest, tooOften);
        Assert.Equal("The interval must be at least 15 minutes.", problem.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(360, details.GetProperty("line").GetProperty("everyMinutes").GetInt32());
    }

    [Fact]
    public async Task Recording_a_fixture_then_testing_the_adapter_against_it()
    {
        host.Sites.Has(Feed, Rss, "application/rss+xml");
        Add(Approved());

        var (untested, before) = await PostAsync("/api/sources/src_0001/test", null);
        var (recorded, fixture) = await PostAsync("/api/sources/src_0001/fixture", null);
        var (tested, test) = await PostAsync("/api/sources/src_0001/test", null);

        Assert.Equal(HttpStatusCode.BadRequest, untested);
        Assert.StartsWith("Record a fixture first", before.GetProperty("title").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, recorded);
        Assert.Equal(2, fixture.GetProperty("items").GetInt32());
        Assert.Equal(HttpStatusCode.OK, tested);
        Assert.True(test.GetProperty("passed").GetBoolean());
        Assert.Equal((2, 2), (test.GetProperty("expected").GetInt32(), test.GetProperty("found").GetInt32()));
        Assert.Single(host.Sites.Visits);
    }

    [Fact]
    public async Task Generating_an_adapter_shows_each_step_and_registers_one_that_passes()
    {
        host.Sites.Has(Page, """<ul><li class="clinic" id="c1">Oakville clinic</li><li class="clinic" id="c2">Milton clinic</li></ul>""");
        host.Model.Writes(Code, new { key = "c1", title = "Oakville clinic" }, new { key = "c2", title = "Milton clinic" });
        Add(Approved(Page, SourceType.Html));

        var (status, started) = await PostAsync("/api/sources/src_0001/adapter", null);
        await host.Generations.Find("src_0001")!.Completion;
        var (_, done) = await GetAsync("/api/sources/src_0001/adapter");

        Assert.Equal(HttpStatusCode.Accepted, status);
        Assert.True(started.GetProperty("running").GetBoolean());
        Assert.False(done.GetProperty("running").GetBoolean());
        Assert.Equal("test", done.GetProperty("step").GetString());
        Assert.True(done.GetProperty("registered").GetBoolean());
        Assert.Equal(2, done.GetProperty("items").GetInt32());
        var (_, details) = await GetAsync("/api/sources/src_0001");
        Assert.Equal("generated", details.GetProperty("line").GetProperty("adapter").GetString());
    }

    [Fact]
    public async Task A_generated_adapter_that_fails_its_test_says_why_and_is_not_registered()
    {
        host.Sites.Has(Page, """<ul><li class="clinic" id="c1">Oakville clinic</li></ul>""");
        host.Model.Writes(Code, new { key = "c1", title = "Oakville Clinic" })
            .Writes(Code, new { key = "c1", title = "Oakville Clinic" });
        Add(Approved(Page, SourceType.Html));

        await PostAsync("/api/sources/src_0001/adapter", null);
        await host.Generations.Find("src_0001")!.Completion;
        var (_, done) = await GetAsync("/api/sources/src_0001/adapter");

        Assert.Equal("test", done.GetProperty("step").GetString());
        Assert.False(done.GetProperty("registered").GetBoolean());
        Assert.Contains("Oakville Clinic", Assert.Single(done.GetProperty("problems").EnumerateArray()).GetString(), StringComparison.Ordinal);
        var (_, details) = await GetAsync("/api/sources/src_0001");
        Assert.Equal(JsonValueKind.Null, details.GetProperty("line").GetProperty("adapter").ValueKind);
    }

    [Fact]
    public async Task A_generation_that_cannot_start_says_why()
    {
        Add(Proposed());

        await PostAsync("/api/sources/src_0001/adapter", null);
        await host.Generations.Find("src_0001")!.Completion;
        var (_, done) = await GetAsync("/api/sources/src_0001/adapter");

        Assert.Equal(JsonValueKind.Null, done.GetProperty("step").ValueKind);
        Assert.Contains("approve", done.GetProperty("error").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task An_action_on_a_missing_source_answers_not_found()
    {
        var (status, problem) = await PostAsync("/api/sources/src_9999/retire", null);

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Equal("No source with that ID.", problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_source_with_no_generation_since_Fonti_started_has_nothing_to_show()
    {
        Add(Approved(Page, SourceType.Html));

        using var response = await browser.Http.GetAsync("/api/sources/src_0001/adapter");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static Source Proposed() =>
        new("Trillium Health · prenatal classes", new Uri("https://trilliumhealth.example/classes"), SourceType.Html)
        {
            TermsUrl = new Uri("https://trilliumhealth.example/terms"),
        };

    private Source Approved(string url = Feed, SourceType type = SourceType.Rss)
    {
        var source = new Source("Approved source", new Uri(url), type);
        source.Approve(TermsVerdict.Allows, host.Clock.GetUtcNow());
        return source;
    }

    private void Add(params Source[] sources)
    {
        using var catalog = host.Catalog.CreateDbContext();
        catalog.AddRange(sources);
        catalog.SaveChanges();
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(string path, object? body)
    {
        using var request = WebHost.Post(path, body ?? new { });
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadFromJsonAsync<JsonElement>());
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> GetAsync(string path)
    {
        using var response = await browser.Http.GetAsync(path);
        return (response.StatusCode, await response.Content.ReadFromJsonAsync<JsonElement>());
    }
}
