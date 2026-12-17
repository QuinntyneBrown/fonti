// Acceptance Test
// Traces to: L2-011, L2-012
// Description: the JSON API adapter reads the item list, key and fields that the source's mapping
// names, and follows every page by a next-page field or a page number.

using Fonti.Adapters.BuiltIn;
using Fonti.Application.Adapters;
using Fonti.Domain.Sources;
using Fonti.Testing;

namespace Fonti.Adapters.Tests.Acceptance;

public sealed class JsonApiAdapterTests
{
    private const string Api = "https://data.example/api/events";

    private readonly FakeSites sites = new();

    [Fact]
    public void It_reports_what_it_needs()
    {
        var info = new JsonApiAdapter().Describe();

        Assert.Equal(("json-api", "1.0.0"), (info.Id, info.Version));
        Assert.Equal([SourceType.JsonApi], info.Types);
        Assert.Equal(["items", "key"], info.RequiredConfig);
        Assert.Contains("next", info.OptionalConfig);
        Assert.Contains("title", info.OptionalConfig);
    }

    [Fact]
    public async Task Items_are_read_with_the_mapping()
    {
        sites.Has(Api, """
            {"data":{"events":[
              {"id":17,"name":"Baby time","when":{"from":"2026-12-19T10:30:00","to":"2026-12-19T11:00:00"},
               "place":"Central branch","link":"/e/17","cost":"Free","tags":["a"]}
            ]}}
            """, "application/json");

        var item = Assert.Single(await Read(new()
        {
            ["items"] = "data.events", ["key"] = "id", ["title"] = "name", ["start"] = "when.from", ["end"] = "when.to",
            ["venue"] = "place", ["url"] = "link", ["price"] = "cost", ["description"] = "tags",
        }));

        Assert.Equal(new SourceItem("17")
        {
            Title = "Baby time", Start = "2026-12-19T10:30:00", End = "2026-12-19T11:00:00", Venue = "Central branch",
            Url = new Uri("https://data.example/e/17"), Price = "Free",
        }, item);
    }

    [Fact]
    public async Task A_list_at_the_top_is_read_with_a_dollar_sign()
    {
        sites.Has(Api, """[{"id":"a"},{"id":"b"}]""", "application/json");

        Assert.Equal(["a", "b"], (await Read(new() { ["items"] = "$", ["key"] = "id" })).Select(i => i.Key));
    }

    [Fact]
    public async Task Every_page_is_read_by_its_next_page_address()
    {
        sites.Has(Api, """{"events":[{"id":1}],"next":"/api/events?page=2"}""", "application/json")
            .Has(Api + "?page=2", """{"events":[{"id":2}],"next":"https://data.example/api/events?page=3"}""", "application/json")
            .Has(Api + "?page=3", """{"events":[{"id":3}],"next":null}""", "application/json");

        var items = await Read(new() { ["items"] = "events", ["key"] = "id", ["next"] = "next" });

        Assert.Equal(["1", "2", "3"], items.Select(i => i.Key));
    }

    [Fact]
    public async Task Every_page_is_read_by_its_next_page_token()
    {
        sites.Has(Api + "?near=toronto", """{"events":[{"id":1}],"meta":{"cursor":"x y"}}""", "application/json")
            .Has(Api + "?near=toronto&after=x%20y", """{"events":[{"id":2}],"meta":{}}""", "application/json");

        var items = await Read(new() { ["items"] = "events", ["key"] = "id", ["next"] = "meta.cursor", ["next-param"] = "after" }, Api + "?near=toronto");

        Assert.Equal(["1", "2"], items.Select(i => i.Key));
    }

    [Fact]
    public async Task Every_page_is_read_by_its_number_until_one_is_empty()
    {
        sites.Has(Api, """{"events":[{"id":1}]}""", "application/json")
            .Has(Api + "?page=2", """{"events":[{"id":2}]}""", "application/json")
            .Has(Api + "?page=3", """{"events":[]}""", "application/json");

        var items = await Read(new() { ["items"] = "events", ["key"] = "id", ["page-param"] = "page" });

        Assert.Equal(["1", "2"], items.Select(i => i.Key));
    }

    [Fact]
    public async Task A_page_that_leads_back_to_one_already_read_ends_the_reading()
    {
        sites.Has(Api, """{"events":[{"id":1}],"next":"/api/events"}""", "application/json");

        Assert.Single(await Read(new() { ["items"] = "events", ["key"] = "id", ["next"] = "next" }));
        Assert.Single(sites.Visits);
    }

    [Theory]
    [InlineData("""{"data":{}}""", "There is no list at data.events.")]
    [InlineData("""{"data":{"events":[{"name":"x"}]}}""", "Item 1 has no id.")]
    [InlineData("not json", "not valid JSON")]
    public async Task What_the_mapping_does_not_find_is_named(string body, string message)
    {
        sites.Has(Api, body, "application/json");

        var failure = await Assert.ThrowsAsync<AdapterException>(() => Read(new() { ["items"] = "data.events", ["key"] = "id" }));

        Assert.Contains(message, failure.Message);
    }

    private async Task<List<SourceItem>> Read(Dictionary<string, string> mapping, string url = Api) =>
        await new JsonApiAdapter().ReadAsync(new AdapterContext(new Uri(url), mapping, null, sites), default).ToListAsync();
}
