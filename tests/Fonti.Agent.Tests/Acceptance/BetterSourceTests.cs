// Acceptance Test
// Traces to: L2-003, L2-007, L2-025, L2-028, L2-043
// Description: the agent prefers an organisation's own feed or API to its web page, takes event
// platforms only through their API and last, and proposes nothing it has not requested.

using System.Text.Json;
using Fonti.Agent.Discovery;
using Fonti.Application.Discovery;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;
using Fonti.Testing;

namespace Fonti.Agent.Tests.Acceptance;

public class BetterSourceTests
{
    private const string Page = "https://library.example/events";
    private const string Feed = "https://library.example/events.rss";
    private const string Platform = "https://tickets.example/toronto";

    private readonly FakeLanguageModel model = new();
    private readonly FakeSites sites = new();

    [Fact]
    public async Task A_feed_is_proposed_in_place_of_the_page_that_names_it()
    {
        model.Finds(Page, Useful(better: [Better("/events.rss", "rss")])).Judges(Feed, Useful());
        sites.Has(Page, "<h2>Storytime</h2>").Has(Feed, "<rss><item><title>Storytime</title></item></rss>");

        var finding = Assert.Single(await Discover());

        Assert.Equal((Feed, SourceType.Rss, Page), (finding.Url.AbsoluteUri, finding.Source!.Type, finding.Source.Origin!.AbsoluteUri));
    }

    [Fact]
    public async Task The_page_is_proposed_when_its_feed_does_not_work()
    {
        model.Finds(Page, Useful(better: [Better("/events.rss", "rss")]));
        sites.Has(Page, "<h2>Storytime</h2>");

        var findings = await Discover();

        Assert.Equal([(Feed, false), (Page, true)], findings.Select(f => (f.Url.AbsoluteUri, f.Rejection is null)));
    }

    [Fact]
    public async Task A_page_cannot_send_the_agent_to_more_than_three_addresses()
    {
        model.Finds(Page, Useful(better: [.. Enumerable.Range(1, 50).Select(n => Better($"/feed{n}", "rss"))]));
        sites.Has(Page, "<h2>Storytime</h2>");

        await Discover();

        Assert.Equal(4, sites.Visits.Count);
    }

    [Fact]
    public async Task An_event_platform_is_not_proposed_by_its_pages()
    {
        model.Finds(Platform, Useful(platform: true));
        sites.Has(Platform, "<h2>Storytime</h2>");

        Assert.Contains("official API", Assert.Single(await Discover()).Rejection);
    }

    [Fact]
    public async Task An_event_platform_is_proposed_through_its_API()
    {
        const string api = "https://api.tickets.example/events?near=toronto";
        model.Finds(Platform, Useful(platform: true, better: [Better(api, "json-api")])).Judges(api, Useful(platform: true));
        sites.Has(Platform, "<h2>Storytime</h2>").Has(api, """{"events":[{"title":"Storytime"}]}""", "application/json");

        var finding = Assert.Single(await Discover());

        Assert.Equal((api, SourceType.JsonApi), (finding.Source!.EntryUrl.AbsoluteUri, finding.Source.Type));
    }

    [Theory]
    [InlineData("forbids", false)]
    [InlineData("allows", true)]
    [InlineData("unclear", true)]
    public async Task A_platform_is_proposed_unless_its_terms_forbid_it(string verdict, bool isProposed)
    {
        const string api = "https://api.tickets.example/events?near=toronto";
        const string terms = "https://tickets.example/terms";
        const string sentence = "Programs may read the API.";
        model.Finds(Platform, Useful(platform: true, better: [Better(api, "json-api", terms: terms)])).Judges(api, Useful()).Reads(terms, verdict, sentence);
        sites.Has(Platform, "<h2>Storytime</h2>").Has(api, """{"events":[{"title":"Storytime"}]}""", "application/json").Has(terms, $"<p>{sentence}</p>");

        var findings = await Discover();

        var finding = findings[0];
        Assert.Equal((api, isProposed), (finding.Url.AbsoluteUri, finding.Rejection is null));
        Assert.Equal(isProposed ? null : "Its terms forbid automated access", finding.Rejection);
        Assert.DoesNotContain(findings.Skip(1), f => f.Rejection is null);
    }

    [Fact]
    public async Task An_organisations_own_source_comes_before_a_platform()
    {
        model.Finds(Platform).Finds(Page, Useful());
        model.Platforms.Add(Platform);
        sites.Has(Page, "<h2>Storytime</h2>");

        Assert.Equal([Page, Platform], (await Discover()).Select(f => f.Url.AbsoluteUri));
    }

    [Theory]
    [InlineData("http://127.0.0.1/admin")]
    [InlineData("file:///etc/passwd")]
    [InlineData("javascript:alert(1)")]
    public async Task An_address_that_is_not_public_is_never_proposed(string address)
    {
        model.Finds(Page, Useful(better: [Better(address, "json-api", "api-key")]));
        sites.Has(Page, "<h2>Storytime</h2>")
            .Fails("http://127.0.0.1/admin", new FetchException(FetchFailure.AddressRefused, "Fonti reads only public http and https addresses."));

        Assert.Equal([Page], (await Discover()).Where(f => f.Source is not null).Select(f => f.Url.AbsoluteUri));
    }

    [Fact]
    public async Task A_bot_check_is_not_taken_for_an_API_that_needs_a_key()
    {
        const string api = "https://api.library.example/";
        model.Finds(Page, Useful(better: [Better(api, "json-api", "api-key")]));
        sites.Has(Page, "<h2>Storytime</h2>").Fails(api, new FetchException(FetchFailure.Challenged, "The source asked for a sign-in or a bot check", 403));

        Assert.Equal([Page], (await Discover()).Where(f => f.Source is not null).Select(f => f.Url.AbsoluteUri));
    }

    [Fact]
    public async Task A_page_with_events_only_behind_a_sign_in_is_kept_as_rejected()
    {
        model.Finds(Page, Useful(access: "sign-in"));
        sites.Has(Page, "<p>Sign in to see events</p>");

        var finding = Assert.Single(await Discover());

        Assert.Equal((SourceState.Rejected, "Needs a sign-in"), (finding.Source!.State, finding.Source.RejectedReason));
    }

    [Fact]
    public async Task One_address_is_checked_once()
    {
        model.Finds(Page, Useful()).Finds("https://www.library.example/events/?utm_source=x", Useful());
        sites.Has(Page, "<h2>Storytime</h2>");

        Assert.Single(await Discover());
    }

    [Fact]
    public async Task Only_items_that_the_page_has_are_kept_and_five_at_most()
    {
        model.Finds(Page, Useful(titles: ["Invented", "One", "Two", "Three &amp; more", "Four", "Five", "Six"]));
        sites.Has(Page, "<li>One<li>Two<li>Three & more<li>Four<li>Five<li>Six");

        var finding = Assert.Single(await Discover());

        Assert.Equal(["One", "Two", "Three &amp; more", "Four", "Five"], finding.Source!.Sample.Select(i => i.Title));
    }

    [Fact]
    public async Task The_model_is_sent_the_topic_and_the_page_and_nothing_else()
    {
        model.Finds(Page, Useful());
        sites.Has(Page, "<h2>Storytime</h2>");

        await Discover();

        var data = JsonDocument.Parse(model.Questions[^1].Data).RootElement;
        Assert.Equal(["brief", "page"], data.EnumerateObject().Select(p => p.Name));
        Assert.Equal("""{"topic":"Library events"}""", data.GetProperty("brief").GetRawText());
        Assert.Equal(["url", "isCut", "text"], data.GetProperty("page").EnumerateObject().Select(p => p.Name));
    }

    private async Task<List<Finding>> Discover()
    {
        List<Finding> findings = [];
        await foreach (var finding in new DiscoveryAgent(model, sites, new TermsReader(model, sites), TimeProvider.System).DiscoverAsync(DiscoveryBrief.For(Topic.Named("Library events")), default))
        {
            findings.Add(finding);
        }

        return findings;
    }

    private static object Useful(string[]? titles = null, bool platform = false, string access = "open", object[]? better = null) => new
    {
        useful = true,
        platform,
        access,
        name = "Library",
        description = "Events",
        reason = "It lists events",
        items = (titles ?? ["Storytime"]).Select(title => new { title }),
        better = better ?? [],
    };

    private static object Better(string url, string type, string access = "open", string? terms = null) =>
        new { url, type, access, terms_url = terms, name = "Better", description = "Events", reason = "It is a feed" };
}
