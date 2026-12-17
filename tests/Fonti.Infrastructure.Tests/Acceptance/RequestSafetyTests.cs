// Acceptance Test
// Traces to: L2-028, L2-029
// Description: the client reads public http and https addresses only, checks every redirect,
// follows at most 5, and stops reading a body that is too large or stalls.

using System.Net;
using Fonti.Application.Fetching;
using Fonti.Infrastructure.Http;
using Fonti.Infrastructure.Tests.Fakes;

namespace Fonti.Infrastructure.Tests.Acceptance;

public class RequestSafetyTests
{
    private const string Feed = "https://library.example/events.rss";

    private readonly FakeWeb web = new(new FakeClock());

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://localhost/", "127.0.0.1")]
    [InlineData("http://2130706433/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://[::ffff:10.0.0.1]/")]
    [InlineData("http://internal.example/", "10.1.2.3")]
    [InlineData("http://internal.example/", "172.16.0.9")]
    [InlineData("http://internal.example/", "192.168.1.1")]
    [InlineData("http://internal.example/", "169.254.169.254")]
    [InlineData("http://internal.example/", "100.64.0.1")]
    [InlineData("http://internal.example/", "224.0.0.1")]
    [InlineData("http://internal.example/", "0.0.0.0")]
    [InlineData("http://internal.example/", "fe80::1")]
    [InlineData("http://internal.example/", "fd00::1")]
    [InlineData("http://internal.example/", "64:ff9b::7f00:1")]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://library.example/events")]
    public async Task An_address_that_is_not_public_is_refused(string url, string? resolvesTo = null)
    {
        if (resolvesTo is not null)
        {
            web.ResolvesTo(new Uri(url).Host, resolvesTo);
        }

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(new FetchRequest(new Uri(url))));

        Assert.Equal(FetchFailure.AddressRefused, failure.Failure);
        Assert.Empty(web.Visits);
    }

    [Fact]
    public async Task The_connection_itself_refuses_a_private_address()
    {
        // The name may resolve differently when the connection is made, so the check is repeated there.
        using var transport = new HttpMessageInvoker(HttpTransport.CreateHandler(new AddressGuard(new FakeWeb(new FakeClock()).ResolvesTo("rebound.example", "127.0.0.1"))));

        var failure = await Assert.ThrowsAsync<HttpRequestException>(() =>
            transport.SendAsync(new HttpRequestMessage(HttpMethod.Get, "http://rebound.example:9/"), default));

        Assert.IsType<FetchException>(failure.InnerException);
    }

    [Theory]
    [InlineData("http://127.0.0.1/admin")]
    [InlineData("file:///etc/passwd")]
    public async Task A_redirect_to_an_address_that_is_not_public_is_refused(string target)
    {
        web.Answers(Feed, () => FakeWeb.Redirect(target));

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(new FetchRequest(new Uri(Feed))));

        Assert.Equal(FetchFailure.AddressRefused, failure.Failure);
        Assert.Single(web.PageVisits);
    }

    [Fact]
    public async Task A_redirect_obeys_the_robots_file_of_its_target()
    {
        web.Answers(Feed, () => FakeWeb.Redirect("https://other.example/private"))
            .Answers("https://other.example/robots.txt", () => FakeWeb.Page("User-agent: *\nDisallow: /private", "text/plain"));

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(new FetchRequest(new Uri(Feed))));

        Assert.Equal(FetchFailure.BlockedByRobots, failure.Failure);
        Assert.Single(web.PageVisits);
    }

    [Fact]
    public async Task Five_redirects_are_followed_and_a_sixth_is_not()
    {
        for (var i = 0; i < 6; i++)
        {
            var next = $"/hop{i + 1}";
            web.Answers($"https://library.example/hop{i}", () => FakeWeb.Redirect(next));
        }

        web.Answers("https://library.example/hop6", () => FakeWeb.Page("done"));

        await using (var reached = await web.Client().FetchAsync(new FetchRequest(new Uri("https://library.example/hop1")), default))
        {
            Assert.Equal("https://library.example/hop6", reached.Url.AbsoluteUri);
        }

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(new FetchRequest(new Uri("https://library.example/hop0"))));
        Assert.Equal(FetchFailure.TooManyRedirects, failure.Failure);
    }

    [Fact]
    public async Task A_key_in_a_header_is_not_sent_on_to_another_host()
    {
        web.Answers(Feed, () => FakeWeb.Redirect("https://other.example/feed")).Answers("https://other.example/feed", () => FakeWeb.Page("ok"));

        await Fetch(new FetchRequest(new Uri(Feed)) { Headers = new Dictionary<string, string> { ["X-Api-Key"] = "not-a-real-key" } });

        var visits = web.PageVisits.ToList();
        Assert.Equal("not-a-real-key", visits[0].Headers["X-Api-Key"]);
        Assert.DoesNotContain("X-Api-Key", visits[1].Headers.Keys);
        Assert.All(web.Visits.Where(v => v.Url.EndsWith("robots.txt")), v => Assert.DoesNotContain("X-Api-Key", v.Headers.Keys));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_body_over_the_limit_stops_the_request(bool lengthIsStated)
    {
        var body = new EndlessBody(FetchRequest.DefaultMaxBytes + 1, lengthIsStated);
        web.Answers(Feed, () => new HttpResponseMessage(HttpStatusCode.OK) { Content = body });

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(new FetchRequest(new Uri(Feed))));

        Assert.Equal("The response is larger than 50 MB.", failure.Message);
        Assert.Single(web.PageVisits);
        Assert.Equal(lengthIsStated ? 0 : FetchRequest.DefaultMaxBytes, body.Read, tolerance: 200_000);
    }

    [Fact]
    public async Task The_owner_can_raise_the_limit_up_to_1_GB()
    {
        web.Answers(Feed, () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new EndlessBody(FetchRequest.DefaultMaxBytes + 1, true) });

        await using var result = await web.Client().FetchAsync(new FetchRequest(new Uri(Feed)) { MaxBytes = FetchRequest.LargestMaxBytes }, default);

        Assert.Equal(FetchRequest.DefaultMaxBytes + 1, result.Body.Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => new FetchRequest(new Uri(Feed)) { MaxBytes = FetchRequest.LargestMaxBytes + 1 });
    }

    [Fact]
    public async Task A_body_that_stalls_times_out()
    {
        web.Answers(Feed, () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new EndlessBody(10, false, stalls: true) });
        var client = web.Client(options: new PoliteHttpOptions { Timeout = TimeSpan.FromMilliseconds(30) });

        var failure = await Assert.ThrowsAsync<FetchException>(async () => await client.FetchAsync(new FetchRequest(new Uri(Feed)), default));

        Assert.Equal(FetchFailure.Timeout, failure.Failure);
    }

    private async Task Fetch(FetchRequest request)
    {
        await using var result = await web.Client().FetchAsync(request, default);
    }

    private sealed class EndlessBody(long length, bool lengthIsStated, bool stalls = false) : HttpContent
    {
        private readonly Reader reader = new(length, stalls);

        public long Read => reader.Count;

        protected override Task<Stream> CreateContentReadStreamAsync() => Task.FromResult<Stream>(reader);

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => throw new NotSupportedException();

        protected override bool TryComputeLength(out long stated)
        {
            stated = length;
            return lengthIsStated;
        }

        private sealed class Reader(long length, bool stalls) : MemoryStream
        {
            public long Count { get; private set; }

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                if (stalls)
                {
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }

                var read = (int)Math.Min(buffer.Length, length - Count);
                buffer.Span[..read].Fill((byte)'x');
                Count += read;
                return read;
            }
        }
    }
}
