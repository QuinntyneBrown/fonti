// Acceptance Test
// Traces to: L2-002, L2-028
// Description: what the agent reads is recognised by its content and becomes plain text, without
// running or loading anything in it.

using System.Text;
using Fonti.Agent.Discovery;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Agent.Tests.Acceptance;

public class PageReaderTests
{
    [Theory]
    [InlineData("<rss version='2.0'><channel><title>Storytime</title></channel></rss>", "application/rss+xml", SourceType.Rss)]
    [InlineData("<rss version='2.0'><channel><title>Storytime</title></channel></rss>", "text/html", SourceType.Rss)]
    [InlineData("<?xml version='1.0'?><feed xmlns='http://www.w3.org/2005/Atom'><title>Storytime</title></feed>", "text/xml", SourceType.Atom)]
    [InlineData("<urlset><url><loc>https://x.example/Storytime</loc></url></urlset>", "application/xml", SourceType.Sitemap)]
    [InlineData("[{\"title\":\"Storytime\"}]", "text/plain", SourceType.JsonApi)]
    [InlineData("title,date\nStorytime,2027-01-05", "text/csv", SourceType.Csv)]
    [InlineData("BEGIN:VCALENDAR\nSUMMARY:Storytime", "text/calendar", SourceType.Download)]
    [InlineData("<!doctype html><p>Storytime<br>", "text/html", SourceType.Html)]
    [InlineData("<html><body><p>Storytime</p></body></html>", "application/xhtml+xml", SourceType.Html)]
    [InlineData("<p>Storytime & more", "", SourceType.Html)]
    public async Task The_type_comes_from_the_content(string body, string type, SourceType expected)
    {
        var page = await Read(body, type);

        Assert.Equal(expected, page.Type);
        Assert.Contains("Storytime", page.Text);
    }

    [Fact]
    public async Task A_web_page_becomes_text_with_its_feeds_links_times_and_structured_data()
    {
        var page = await Read("""
            <html><head><title>Library</title><link rel="alternate" type="application/rss+xml" title="All events" href="/events.rss">
            <script type="application/ld+json">{"@type":"Event","name":"Storytime"}</script><script>secretScript()</script><style>.x{}</style></head>
            <body><p>Join <a href="e/1">Music</a> at <time datetime="2027-01-05T10:00">ten</time></p><template>hidden</template></body></html>
            """);

        Assert.Contains("Feed: All events [application/rss+xml https://library.example/events.rss]", page.Text);
        Assert.Contains("\"name\":\"Storytime\"", page.Text);
        Assert.Contains("Join Music [https://library.example/e/1] at ten [2027-01-05T10:00]", page.Text);
        Assert.DoesNotContain("secretScript", page.Text);
        Assert.DoesNotContain("hidden", page.Text);
    }

    [Fact]
    public async Task A_long_page_is_cut()
    {
        var page = await Read("<p>" + new string('x', PageReader.LongestText * 2) + "</p>");

        Assert.Equal((PageReader.LongestText, true), (page.Text.Length, page.IsCut));
    }

    [Fact]
    public async Task A_deeply_nested_page_is_read() =>
        Assert.Contains("Storytime", (await Read(string.Concat(Enumerable.Repeat("<div>", 20_000)) + "Storytime")).Text);

    [Fact]
    public async Task A_file_that_is_not_text_has_none() => Assert.Empty((await Read("%PDF-1.7\0\0\u0001", "application/pdf")).Text);

    [Fact]
    public async Task A_document_type_cannot_load_or_expand_anything()
    {
        var page = await Read("""<!DOCTYPE rss [<!ENTITY f SYSTEM "file:///etc/hosts">]><rss><channel><title>&f;</title></channel></rss>""", "text/xml");

        Assert.DoesNotContain("localhost", page.Text);
    }

    private static Task<Page> Read(string body, string type = "text/html")
    {
        var headers = new Dictionary<string, string> { ["Content-Type"] = type };
        return PageReader.ReadAsync(new FetchResult(new Uri("https://library.example/events"), 200, headers, new MemoryStream(Encoding.UTF8.GetBytes(body))), default);
    }
}
