// Acceptance Test
// Traces to: L2-011, L2-012, L2-030
// Description: the CSV adapter keys each row by the column the mapping names, and the sitemap
// adapter keys each page by its address.

using System.IO.Compression;
using System.Text;
using Fonti.Adapters.BuiltIn;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;
using Fonti.Testing;

namespace Fonti.Adapters.Tests.Acceptance;

public sealed class CsvAndSitemapAdapterTests
{
    private const string Csv = "https://data.example/events.csv";
    private const string Sitemap = "https://library.example/sitemap.xml";

    private readonly FakeSites sites = new();

    [Fact]
    public void The_CSV_adapter_needs_a_key_column()
    {
        var info = new CsvAdapter().Describe();

        Assert.Equal(["key"], info.RequiredConfig);
        Assert.Equal([SourceType.Csv], info.Types);
    }

    [Fact]
    public async Task Rows_are_keyed_by_their_column_and_read_by_their_names()
    {
        sites.Has(Csv, "\uFEFFEvent ID,Title,Start,Where\r\n17,\"Baby time, with songs\",2026-12-19T10:30,\"Central \"\"main\"\" branch\"\r\n\r\n18,Toddlers,,\n", "text/csv");

        var items = await ReadCsv(new() { ["key"] = "Event ID", ["venue"] = "Where" });

        Assert.Equal(
            [new SourceItem("17") { Title = "Baby time, with songs", Start = "2026-12-19T10:30:00", Venue = "Central \"main\" branch" }, new SourceItem("18") { Title = "Toddlers" }],
            items);
    }

    [Theory]
    [InlineData("id;title\n1;A\n", null)]
    [InlineData("id\ttitle\n1\tA\n", null)]
    [InlineData("id|title\n1|A\n", "|")]
    public async Task The_separator_is_found_or_named(string csv, string? delimiter)
    {
        sites.Has(Csv, csv, "text/csv");
        Dictionary<string, string> mapping = new() { ["key"] = "id" };
        if (delimiter is not null)
        {
            mapping["delimiter"] = delimiter;
        }

        Assert.Equal(new SourceItem("1") { Title = "A" }, Assert.Single(await ReadCsv(mapping)));
    }

    [Theory]
    [InlineData("name,title\n1,A\n", "The CSV has no column named id. Its columns are: name, title.")]
    [InlineData("id,title\n,A\n", "Row 2 has no id.")]
    [InlineData("id,title\n1,\"A\n", "Row 2 has a quote that is never closed.")]
    public async Task A_CSV_that_does_not_fit_is_refused_with_the_reason(string csv, string message)
    {
        sites.Has(Csv, csv, "text/csv");

        Assert.Equal(message, (await Assert.ThrowsAsync<AdapterException>(() => ReadCsv(new() { ["key"] = "id" }))).Message);
    }

    [Fact]
    public async Task A_sitemap_gives_each_page_by_its_address()
    {
        sites.Has(Sitemap, """
            <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
              <url><loc>https://library.example/events/17</loc><lastmod>2026-12-17T09:00:00-05:00</lastmod></url>
              <url><loc> https://library.example/events/18 </loc></url>
            </urlset>
            """, "application/xml");

        Assert.Equal(
            [
                new SourceItem("https://library.example/events/17") { Url = new Uri("https://library.example/events/17"), Published = new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.FromHours(-5)) },
                new SourceItem("https://library.example/events/18") { Url = new Uri("https://library.example/events/18") },
            ],
            await ReadSitemap());
    }

    [Fact]
    public async Task A_sitemap_index_is_followed_to_its_sitemaps()
    {
        sites.Has(Sitemap, """<sitemapindex><sitemap><loc>https://library.example/events.xml</loc></sitemap></sitemapindex>""", "application/xml")
            .Has("https://library.example/events.xml", """<urlset><url><loc>https://library.example/events/17</loc></url></urlset>""", "application/xml");

        Assert.Equal(["https://library.example/events/17"], (await ReadSitemap()).Select(i => i.Key));
    }

    [Fact]
    public async Task A_compressed_sitemap_is_read()
    {
        using var packed = new MemoryStream();
        await using (var zip = new GZipStream(packed, CompressionLevel.Fastest, leaveOpen: true))
        {
            await zip.WriteAsync(Encoding.UTF8.GetBytes("<urlset><url><loc>https://library.example/events/17</loc></url></urlset>"));
        }

        sites.Has(Sitemap, packed.ToArray(), "application/gzip");

        Assert.Single(await ReadSitemap());
    }

    [Fact]
    public async Task A_sitemap_reads_no_DTD() =>
        Assert.Contains("not well-formed", (await Assert.ThrowsAsync<AdapterException>(() =>
        {
            sites.Has(Sitemap, """<!DOCTYPE u [<!ENTITY x SYSTEM "file:///etc/passwd">]><urlset><url><loc>&x;</loc></url></urlset>""", "application/xml");
            return ReadSitemap();
        })).Message);

    [Fact]
    public async Task A_row_without_a_key_is_skipped_and_counted_when_others_can_be_read()
    {
        sites.Has(Csv, "id,title\n1,A\n,B\n3,C\n", "text/csv");
        var context = new AdapterContext(new Uri(Csv), new Dictionary<string, string> { ["key"] = "id" }, null, sites);

        var items = await new CsvAdapter().ReadAsync(context, default).ToListAsync();

        Assert.Equal(["1", "3"], items.Select(i => i.Key));
        Assert.Equal(1, context.Unreadable);
    }

    private async Task<List<SourceItem>> ReadCsv(Dictionary<string, string> mapping) =>
        await new CsvAdapter().ReadAsync(new AdapterContext(new Uri(Csv), mapping, null, sites), default).ToListAsync();

    private async Task<List<SourceItem>> ReadSitemap() =>
        await new SitemapAdapter().ReadAsync(new AdapterContext(new Uri(Sitemap), new Dictionary<string, string>(), null, sites), default).ToListAsync();
}
