// Acceptance Test
// Traces to: L2-007
// Description: addresses that reach the same data have one canonical form.

using Fonti.Domain.Sources;

namespace Fonti.Domain.Tests.Sources;

public class UrlNormalizerTests
{
    [Theory]
    [InlineData("HTTPS://library.example/events")]
    [InlineData("https://Library.EXAMPLE/events")]
    [InlineData("https://www.library.example/events")]
    [InlineData("https://library.example:443/events")]
    [InlineData("https://library.example/events/")]
    [InlineData("https://library.example/events#today")]
    [InlineData("https://library.example/events?")]
    [InlineData("https://library.example/events?utm_source=news&UTM_Medium=email")]
    [InlineData("https://library.example/events/?fbclid=1&gclid=2#top")]
    public void The_same_address_written_differently_is_one(string url) =>
        Assert.Equal("https://library.example/events", Canonical(url));

    [Fact]
    public void The_order_of_parameters_does_not_matter() => Assert.Equal(
        Canonical("https://library.example/events?branch=2&age=0&utm_campaign=x"),
        Canonical("https://library.example/events?age=0&branch=2"));

    [Theory]
    [InlineData("http://library.example/events")]
    [InlineData("https://library.example/Events")]
    [InlineData("https://library.example:8443/events")]
    [InlineData("https://kids.library.example/events")]
    [InlineData("https://library.example/events?page=2")]
    [InlineData("https://library.example/events.rss")]
    public void Addresses_that_may_differ_in_data_stay_apart(string url) =>
        Assert.NotEqual("https://library.example/events", Canonical(url));

    [Fact]
    public void The_front_page_has_one_form() =>
        Assert.Equal(Canonical("https://library.example"), Canonical("https://www.library.example/"));

    private static string Canonical(string url) => UrlNormalizer.Canonicalize(new Uri(url));
}
