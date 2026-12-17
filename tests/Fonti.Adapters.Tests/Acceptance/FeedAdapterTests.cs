// Acceptance Test
// Traces to: L2-011, L2-012, L2-030
// Description: the feed adapter reads RSS and Atom, with the entry's guid or id as its key, gives
// only what the feed states, and never loads anything a feed refers to.

using Fonti.Adapters.BuiltIn;
using Fonti.Application.Adapters;
using Fonti.Domain.Sources;
using Fonti.Testing;

namespace Fonti.Adapters.Tests.Acceptance;

public sealed class FeedAdapterTests
{
    private static readonly Uri Url = new("https://library.example/events.rss");

    private readonly FakeSites sites = new();

    [Fact]
    public void It_reports_what_it_is()
    {
        var info = new FeedAdapter().Describe();

        Assert.Equal("feed", info.Id);
        Assert.Equal("1.0.0", info.Version);
        Assert.Equal([SourceType.Rss, SourceType.Atom], info.Types);
        Assert.Empty(info.RequiredConfig);
    }

    [Fact]
    public async Task An_RSS_item_is_read_with_its_guid_as_the_key()
    {
        var item = Assert.Single(await Read("""
            <rss version="2.0"><channel><title>Events</title><item>
              <guid isPermaLink="false">event-17</guid><title>Baby &amp;amp; me</title><link>https://library.example/e/17</link>
              <description>&lt;p&gt;Songs and &lt;b&gt;rhymes&lt;/b&gt;&lt;/p&gt;</description>
              <pubDate>Thu, 17 Dec 2026 09:00:00 EST</pubDate>
              <enclosure url="https://library.example/17.jpg" type="image/jpeg" length="1"/>
            </item></channel></rss>
            """));

        Assert.Equal(new SourceItem("event-17")
        {
            Title = "Baby & me",
            Url = new Uri("https://library.example/e/17"),
            Description = "Songs and rhymes",
            Published = new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.FromHours(-5)),
            Image = new Uri("https://library.example/17.jpg"),
        }, item);
    }

    [Fact]
    public async Task An_Atom_entry_is_read_with_its_id_as_the_key()
    {
        var item = Assert.Single(await Read("""
            <feed xmlns="http://www.w3.org/2005/Atom"><title>Events</title><entry>
              <id>tag:library.example,2026:17</id><title type="html">Baby time</title>
              <link rel="self" href="/e/17.atom"/><link rel="alternate" href="/e/17"/>
              <published>2026-12-17T09:00:00-05:00</published><content type="html">&lt;p&gt;Songs&lt;/p&gt;</content>
            </entry></feed>
            """));

        Assert.Equal(new SourceItem("tag:library.example,2026:17")
        {
            Title = "Baby time",
            Url = new Uri("https://library.example/e/17"),
            Description = "Songs",
            Published = new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.FromHours(-5)),
        }, item);
    }

    [Fact]
    public async Task An_RSS_1_item_outside_the_channel_is_read()
    {
        var item = Assert.Single(await Read("""
            <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns="http://purl.org/rss/1.0/" xmlns:ev="http://purl.org/rss/1.0/modules/event/">
              <channel rdf:about="https://library.example/"><title>Events</title></channel>
              <item rdf:about="https://library.example/e/17"><title>Baby time</title><link>https://library.example/e/17</link>
                <ev:startdate>2026-12-19T10:30:00-05:00</ev:startdate><ev:enddate>2026-12-19T11:00:00-05:00</ev:enddate>
                <ev:location>Central branch</ev:location><ev:organizer>Library</ev:organizer></item>
            </rdf:RDF>
            """));

        Assert.Equal(
            ("https://library.example/e/17", "2026-12-19T10:30:00-05:00", "2026-12-19T11:00:00-05:00", "Central branch", "Library"),
            (item.Key, item.Start, item.End, item.Venue, item.Organiser));
    }

    [Theory]
    [InlineData("<x:dtstart>20261219T103000Z</x:dtstart>", "2026-12-19T10:30:00+00:00")]
    [InlineData("<x:dtstart>20261219T103000</x:dtstart>", "2026-12-19T10:30:00")]
    [InlineData("<x:start_date_local>2026-12-19T10:30</x:start_date_local>", "2026-12-19T10:30:00")]
    [InlineData("<x:startdate>2026-12-19</x:startdate>", "2026-12-19")]
    [InlineData("<x:date>2026-12-19</x:date><x:start>10:30:00</x:start>", "2026-12-19T10:30:00")]
    [InlineData("<x:startdate>Sat, 19 Dec 2026 10:30:00 -0500</x:startdate>", "2026-12-19T10:30:00-05:00")]
    [InlineData("<x:startdate>Some Saturday</x:startdate>", null)]
    [InlineData("<pubDate>Sat, 19 Dec 2026 10:30:00 -0500</pubDate>", null)]
    public async Task A_start_is_given_as_the_feed_states_it_and_never_guessed(string xml, string? start)
    {
        var item = Assert.Single(await Read($"""<rss xmlns:x="urn:x"><channel><item><guid>1</guid><title>A</title>{xml}</item></channel></rss>"""));

        Assert.Equal(start, item.Start);
    }

    [Theory]
    [InlineData("<link>https://library.example/e/1</link><title>A</title>", "https://library.example/e/1")]
    [InlineData("<title>A</title><pubDate>Thu, 17 Dec 2026 09:00:00 GMT</pubDate>", "A|2026-12-17T09:00:00.0000000+00:00")]
    public async Task An_item_without_a_guid_has_another_key_that_stays_the_same(string xml, string key)
    {
        var feed = $"<rss><channel><item>{xml}</item></channel></rss>";

        Assert.Equal(key, Assert.Single(await Read(feed)).Key);
        Assert.Equal(key, Assert.Single(await Read(feed)).Key);
    }

    [Fact]
    public async Task An_item_with_nothing_to_know_it_by_is_left_out() =>
        Assert.Single(await Read("<rss><channel><item><description>Hm</description></item><item><guid>1</guid></item></channel></rss>"));

    [Fact]
    public async Task A_feed_with_no_item_that_can_be_read_fails_and_says_why()
    {
        var failure = await Assert.ThrowsAsync<AdapterException>(() => Read("<rss><channel><item><description>Hm</description></item></channel></rss>"));

        Assert.Equal("Entry 1 has no guid, id, link or title.", failure.Message);
    }

    [Fact]
    public async Task A_guid_that_is_an_address_stands_in_for_a_missing_link() =>
        Assert.Equal("https://library.example/e/1", Assert.Single(await Read("<rss><channel><item><guid>https://library.example/e/1</guid></item></channel></rss>")).Url?.AbsoluteUri);

    [Fact]
    public async Task Space_before_the_XML_declaration_does_no_harm() =>
        Assert.Single(await Read("\n  <?xml version=\"1.0\"?><rss><channel><item><guid>1</guid></item></channel></rss>"));

    [Fact]
    public async Task An_external_entity_is_never_loaded()
    {
        var failure = await Assert.ThrowsAsync<AdapterException>(() => Read("""
            <!DOCTYPE rss [<!ENTITY secret SYSTEM "file:///etc/passwd">]>
            <rss><channel><item><guid>1</guid><title>&secret;</title></item></channel></rss>
            """));

        Assert.Contains("not well-formed", failure.Message);
        Assert.Equal([Url.AbsoluteUri], sites.Visits);
    }

    [Theory]
    [InlineData("<html><body>Not here any more</body></html>", "not an RSS or Atom feed")]
    [InlineData("<rss><channel><item>", "not well-formed")]
    [InlineData("Hello", "not well-formed")]
    public async Task Anything_else_is_refused_with_the_reason(string body, string reason) =>
        Assert.Contains(reason, (await Assert.ThrowsAsync<AdapterException>(() => Read(body))).Message);

    private async Task<List<SourceItem>> Read(string body)
    {
        sites.Has(Url.AbsoluteUri, body, "application/rss+xml");
        return await new FeedAdapter().ReadAsync(new AdapterContext(Url, new Dictionary<string, string>(), null, sites), default).ToListAsync();
    }
}
