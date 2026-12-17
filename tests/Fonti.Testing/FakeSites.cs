using System.Text;
using Fonti.Application.Fetching;
using Fonti.Application.Runs;

namespace Fonti.Testing;

/// <summary>A polite client for sites that answer from memory. Any other address answers 404. Each request counts for its run.</summary>
public sealed class FakeSites : IPoliteHttpClient
{
    private readonly Dictionary<string, Func<FetchResult>> pages = [];

    public List<string> Visits { get; } = [];

    /// <summary>The same visits, with what each request asked for.</summary>
    public List<FetchRequest> Requests { get; } = [];

    public FakeSites Has(string url, string body, string type = "text/html; charset=utf-8")
    {
        pages[url] = () => new FetchResult(
            new Uri(url), 200, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Content-Type"] = type },
            new MemoryStream(Encoding.UTF8.GetBytes(body)));
        return this;
    }

    public FakeSites Fails(string url, FetchException failure)
    {
        pages[url] = () => throw failure;
        return this;
    }

    public Task<FetchResult> FetchAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RunScope.Current?.CountRequest();
        Visits.Add(request.Url.AbsoluteUri);
        Requests.Add(request);
        return pages.TryGetValue(request.Url.AbsoluteUri, out var page)
            ? Task.FromResult(page())
            : throw new FetchException(FetchFailure.Refused, $"{request.Url.IdnHost} answered 404.", 404);
    }
}
