// Acceptance Test
// Traces to: L2-024, L2-033
// Description: requests to one host are at least a second apart, Retry-After is honoured up to
// 10 minutes, and only temporary failures are retried, after 2, 4 and 8 seconds.

using Fonti.Application.Fetching;
using Fonti.Application.Settings;
using Fonti.Infrastructure.Http;
using Fonti.Infrastructure.Tests.Fakes;

namespace Fonti.Infrastructure.Tests.Acceptance;

public class RequestPacingTests
{
    private const string Feed = "https://library.example/events.rss";

    private readonly FakeClock clock = new();
    private readonly FakeWeb web;

    public RequestPacingTests() => web = new FakeWeb(clock);

    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(3, 0, 3)]
    [InlineData(1, 5, 5)]
    [InlineData(3, 2, 3)]
    public async Task Requests_to_one_host_wait_for_the_slowest_limit(double owners, double sources, double expected)
    {
        web.Answers(Feed, Ok);
        var client = web.Client(settings: new FontiSettings { Contact = "you@example.com", DelaySeconds = owners });
        var request = new FetchRequest(new Uri(Feed)) { Delay = TimeSpan.FromSeconds(sources) };

        await Task.WhenAll(Fetch(client, request), Fetch(client, request), Fetch(client, request));

        var visits = web.Visits.ToList();
        Assert.Equal(4, visits.Count);
        Assert.All(visits.Zip(visits.Skip(1)), pair => Assert.True(pair.Second.At - pair.First.At >= TimeSpan.FromSeconds(expected)));
    }

    [Fact]
    public async Task Different_hosts_do_not_wait_for_each_other()
    {
        web.Answers(Feed, Ok).Answers("https://parks.example/events.rss", Ok);
        var client = web.Client();

        await Fetch(client, new FetchRequest(new Uri(Feed)));
        var before = clock.Pauses.Count;
        await Fetch(client, new FetchRequest(new Uri("https://parks.example/events.rss")));

        Assert.Equal(before + 1, clock.Pauses.Count);
        Assert.Equal(2, clock.Pauses.Count);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(503)]
    public async Task Retry_after_is_waited_for(int status)
    {
        web.Answers(Feed, () => FakeWeb.Wait(status, TimeSpan.FromSeconds(90)), Ok);

        await Fetch(web.Client(), new FetchRequest(new Uri(Feed)));

        var visits = web.PageVisits.ToList();
        Assert.Equal(2, visits.Count);
        Assert.True(visits[1].At - visits[0].At >= TimeSpan.FromSeconds(90));
    }

    [Fact]
    public async Task A_wait_of_more_than_10_minutes_is_not_waited_for()
    {
        web.Answers(Feed, () => FakeWeb.Wait(429, TimeSpan.FromMinutes(11)), Ok);

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(web.Client(), new FetchRequest(new Uri(Feed))));

        Assert.Equal(FetchFailure.WaitTooLong, failure.Failure);
        Assert.Single(web.PageVisits);
        Assert.DoesNotContain(clock.Pauses, p => p > TimeSpan.FromSeconds(10));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(408)]
    [InlineData(429)]
    public async Task A_temporary_failure_is_tried_again_after_2_4_and_8_seconds(int status)
    {
        web.Answers(Feed, () => FakeWeb.Status(status));

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(web.Client(), new FetchRequest(new Uri(Feed))));

        Assert.Equal(status, failure.Status);
        var visits = web.PageVisits.Select(v => v.At).ToList();
        Assert.Equal(4, visits.Count);
        Assert.All(new[] { 2, 4, 8 }.Select((seconds, i) => (seconds, waited: visits[i + 1] - visits[i])), step =>
            Assert.InRange(step.waited, TimeSpan.FromSeconds(step.seconds), TimeSpan.FromSeconds(step.seconds + 1)));
    }

    [Fact]
    public async Task A_timeout_and_a_lost_connection_are_tried_again()
    {
        web.NeverAnswers(Feed);
        var options = new PoliteHttpOptions { Timeout = TimeSpan.FromMilliseconds(20) };
        var timeout = await Assert.ThrowsAsync<FetchException>(() => Fetch(web.Client(options: options), new FetchRequest(new Uri(Feed))));
        Assert.Equal(FetchFailure.Timeout, timeout.Failure);
        Assert.Equal(4, web.PageVisits.Count());

        web.Answers(Feed, () => throw new HttpRequestException("Connection reset"), Ok);
        await Fetch(web.Client(), new FetchRequest(new Uri(Feed)));
        Assert.Equal(6, web.PageVisits.Count());
    }

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(410)]
    public async Task Any_other_refusal_is_not_tried_again(int status)
    {
        web.Answers(Feed, () => FakeWeb.Status(status));

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch(web.Client(), new FetchRequest(new Uri(Feed))));

        Assert.Equal((FetchFailure.Refused, status), (failure.Failure, failure.Status!.Value));
        Assert.Single(web.PageVisits);
    }

    [Fact]
    public async Task Stopping_is_not_a_timeout_and_is_not_tried_again()
    {
        web.NeverAnswers(Feed);
        using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await web.Client().FetchAsync(new FetchRequest(new Uri(Feed)), stop.Token));

        Assert.Single(web.PageVisits);
    }

    private static HttpResponseMessage Ok() => FakeWeb.Page("<rss/>", "application/rss+xml");

    private static async Task Fetch(PoliteHttpClient client, FetchRequest request)
    {
        await using var result = await client.FetchAsync(request, default);
    }
}
