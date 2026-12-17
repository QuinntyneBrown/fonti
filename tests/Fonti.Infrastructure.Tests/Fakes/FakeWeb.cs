using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Fonti.Application.Settings;
using Fonti.Infrastructure.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fonti.Infrastructure.Tests.Fakes;

/// <summary>Sites that answer from memory. Each URL gives its answers in turn and then repeats the last one.</summary>
internal sealed class FakeWeb(FakeClock clock) : HttpMessageHandler, IHostResolver
{
    private readonly Dictionary<string, Queue<Func<CancellationToken, Task<HttpResponseMessage>>>> answers = [];
    private readonly Dictionary<string, IPAddress> hosts = [];

    public List<Visit> Visits { get; } = [];

    public IEnumerable<Visit> PageVisits => Visits.Where(v => !v.Url.EndsWith("/robots.txt", StringComparison.Ordinal));

    /// <summary>A client on this web, with the owner's contact set.</summary>
    public PoliteHttpClient Client(IRobotsStore? robots = null, PoliteHttpOptions? options = null, FontiSettings? settings = null)
    {
        var store = new FixedSettings(settings ?? new FontiSettings { Contact = "you@example.com" });
        return new PoliteHttpClient(
            new HttpTransport(new IdentityHandler(store)
            {
                InnerHandler = new RequestLogHandler(NullLogger<RequestLogHandler>.Instance, clock) { InnerHandler = this },
            }),
            store, new AddressGuard(this), robots ?? new MemoryRobotsStore(), new HostGate(clock, clock), clock, clock, options ?? new PoliteHttpOptions());
    }

    public FakeWeb Answers(string url, params Func<HttpResponseMessage>[] responses)
    {
        answers[url] = new(responses.Select(r => (Func<CancellationToken, Task<HttpResponseMessage>>)(_ => Task.FromResult(r()))));
        return this;
    }

    public FakeWeb NeverAnswers(string url)
    {
        answers[url] = new([async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException();
        }]);
        return this;
    }

    public FakeWeb ResolvesTo(string host, string address)
    {
        hosts[host] = IPAddress.Parse(address);
        return this;
    }

    public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken) =>
        Task.FromResult<IPAddress[]>([hosts.GetValueOrDefault(host, IPAddress.Parse("93.184.215.14"))]);

    public static HttpResponseMessage Page(string body, string type = "text/html", HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, type) };

    public static HttpResponseMessage Status(int status) => new((HttpStatusCode)status);

    public static HttpResponseMessage Wait(int status, TimeSpan time)
    {
        var response = Status(status);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(time);
        return response;
    }

    public static HttpResponseMessage Redirect(string to)
    {
        var response = Status(302);
        response.Headers.Location = new Uri(to, UriKind.RelativeOrAbsolute);
        return response;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.AbsoluteUri;
        Visits.Add(new Visit(url, clock.GetUtcNow(), request.Headers.ToDictionary(h => h.Key, h => string.Join(' ', h.Value))));
        if (!answers.TryGetValue(url, out var queue))
        {
            return Task.FromResult(Status(404));
        }

        return (queue.Count > 1 ? queue.Dequeue() : queue.Peek())(cancellationToken);
    }

    private sealed class FixedSettings(FontiSettings settings) : ISettingsStore
    {
        public Task<FontiSettings> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(settings);

        public Task SaveAsync(FontiSettings changed, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}

internal sealed record Visit(string Url, DateTimeOffset At, IReadOnlyDictionary<string, string> Headers);

internal sealed class MemoryRobotsStore : IRobotsStore
{
    private readonly Dictionary<string, RobotsFile> files = [];

    public Task<RobotsFile?> FindAsync(string origin, CancellationToken cancellationToken) =>
        Task.FromResult(files.GetValueOrDefault(origin));

    public Task SaveAsync(RobotsFile file, CancellationToken cancellationToken)
    {
        files[file.Origin] = file;
        return Task.CompletedTask;
    }
}
