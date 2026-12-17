// Acceptance Test
// Traces to: L2-023
// Description: robots.txt is read as RFC 9309 describes, with Crawl-delay.

using Fonti.Domain.Robots;

namespace Fonti.Domain.Tests.Robots;

public class RobotsRulesTests
{
    [Theory]
    [InlineData("User-agent: *\nDisallow:", "/any", true)]
    [InlineData("User-agent: *\nDisallow: /a\nAllow: /a/b", "/a/b/c", true)]
    [InlineData("User-agent: *\nAllow: /a/b\nDisallow: /a", "/a/c", false)]
    [InlineData("User-agent: *\nAllow: /page\nDisallow: /page", "/page", true)]
    [InlineData("User-agent: *\nDisallow: /*.pdf$", "/files/a.pdf", false)]
    [InlineData("User-agent: *\nDisallow: /*.pdf$", "/files/a.pdf?x=1", true)]
    [InlineData("User-agent: *\nDisallow: /*?sort=", "/events?sort=date", false)]
    [InlineData("User-agent: *\nDisallow: /caf%C3%A9", "/caf%c3%a9/menu", false)]
    [InlineData("User-agent: *\nDisallow: /café", "/caf%C3%A9", false)]
    [InlineData("User-agent: *\nDisallow: /%7Eann", "/~ann/", false)]
    [InlineData("USER-AGENT: Fonti\nDISALLOW: / # all of it", "/x", false)]
    [InlineData("User-agent: Fonti/1.0\nDisallow: /", "/x", false)]
    [InlineData("User-agent: fontibot\nDisallow: /", "/x", true)]
    [InlineData("User-agent: bing\nUser-agent: *\nDisallow: /x", "/x", false)]
    [InlineData("User-agent: *\nDisallow: /x\n\nUser-agent: fonti\nDisallow: /y", "/x", true)]
    [InlineData("User-agent: fonti\nDisallow: /x\n\nUser-agent: a\nDisallow: /\n\nUser-agent: fonti\nDisallow: /y", "/y", false)]
    [InlineData("Disallow: /before-any-agent", "/before-any-agent", true)]
    [InlineData("User-agent: *\nDisallow: /", "/robots.txt", true)]
    [InlineData("\uFEFFUser-agent: *\r\nDisallow: /x\r\n", "/x", false)]
    [InlineData("<html>Not a robots file</html>", "/x", true)]
    public void A_path_is_allowed_or_not(string file, string path, bool allowed) =>
        Assert.Equal(allowed, RobotsRules.Parse(file, "Fonti").Allows(path));

    [Theory]
    [InlineData("User-agent: *\nCrawl-delay: 2.5", 2.5)]
    [InlineData("User-agent: *\nCrawl-delay: 9\n\nUser-agent: fonti\nCrawl-delay: 4", 4d)]
    [InlineData("User-agent: *\nCrawl-delay: soon", null)]
    [InlineData("User-agent: *\nCrawl-delay: -1", null)]
    [InlineData("User-agent: *\nDisallow: /", null)]
    public void Crawl_delay_is_read(string file, double? seconds) =>
        Assert.Equal(seconds, RobotsRules.Parse(file, "Fonti").CrawlDelay?.TotalSeconds);

    [Fact]
    public void A_hostile_pattern_is_matched_quickly()
    {
        var pattern = string.Concat(Enumerable.Repeat("/*a", 500)) + "$";
        var rules = RobotsRules.Parse($"User-agent: *\nDisallow: {pattern}", "Fonti");

        var watch = System.Diagnostics.Stopwatch.StartNew();
        rules.Allows("/" + string.Concat(Enumerable.Repeat("a/", 5_000)) + "b");

        Assert.True(watch.ElapsedMilliseconds < 500);
    }
}
