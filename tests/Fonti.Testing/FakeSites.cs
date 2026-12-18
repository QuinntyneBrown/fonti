using Fonti.Application.Campaigns;
using System.Text;
using Fonti.Application.Fetching;
using Fonti.Application.Runs;

namespace Fonti.Testing;

/// <summary>
/// A polite client for sites that answer from memory. Any other address answers 404. Each request
/// counts for its run. Set the pages up before the command runs.
/// </summary>
public sealed class FakeSites : IPoliteHttpClient
{
    private readonly Dictionary<string, Func<FetchResult>> pages = [];
    private readonly Dictionary<string, (string? ETag, string? LastModified)> conditional = [];

    public List<string> Visits { get; } = [];

    /// <summary>The same visits, with what each request asked for.</summary>
    public List<FetchRequest> Requests { get; } = [];

    /// <summary>Called before each request is answered, such as to press Ctrl+C.</summary>
    public Action<FetchRequest> OnFetch { get; set; } = _ => { };

    public FakeSites Has(string url, string body, string type = "text/html; charset=utf-8") => Has(url, Encoding.UTF8.GetBytes(body), type);

    /// <summary>A page whose body is a stream the test makes for each request, such as one that notes how far it was read.</summary>
    public FakeSites Has(string url, Func<Stream> body, string type)
    {
        pages[url] = () => new FetchResult(
            new Uri(url), 200, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Content-Type"] = type }, body());
        return this;
    }

    public FakeSites Has(string url, byte[] body, string type)
    {
        pages[url] = () => new FetchResult(
            new Uri(url), 200, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Content-Type"] = type }, new MemoryStream(body));
        return this;
    }

    /// <summary>
    /// A page with a version: it sends its ETag and Last-Modified headers, and answers 304 with no body
    /// to a request whose If-None-Match or If-Modified-Since names that version.
    /// </summary>
    public FakeSites HasVersion(string url, string body, string type, string? etag = null, string? lastModified = null)
    {
        conditional[url] = (etag, lastModified);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Content-Type"] = type };
        if (etag is not null)
        {
            headers["ETag"] = etag;
        }

        if (lastModified is not null)
        {
            headers["Last-Modified"] = lastModified;
        }

        pages[url] = () => new FetchResult(new Uri(url), 200, headers, new MemoryStream(Encoding.UTF8.GetBytes(body)));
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
        UsageMeter.Current?.CountRequest();

        // A batch runs jobs together, so requests can arrive at the same time.
        lock (pages)
        {
            Visits.Add(request.Url.AbsoluteUri);
            Requests.Add(request);
        }

        OnFetch(request);
        cancellationToken.ThrowIfCancellationRequested();
        if (conditional.TryGetValue(request.Url.AbsoluteUri, out var version)
            && ((version.ETag is not null && request.Headers.GetValueOrDefault("If-None-Match") == version.ETag)
                || (version.LastModified is not null && request.Headers.GetValueOrDefault("If-Modified-Since") == version.LastModified)))
        {
            return Task.FromResult(new FetchResult(request.Url, 304, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), new MemoryStream()));
        }

        return pages.TryGetValue(request.Url.AbsoluteUri, out var page)
            ? Task.FromResult(page())
            : throw new FetchException(FetchFailure.Refused, $"{request.Url.IdnHost} answered 404.", 404);
    }
}
