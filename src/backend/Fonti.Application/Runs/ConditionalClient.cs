using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Application.Runs;

/// <summary>
/// Asks each address only for what changed since the version it last answered with, and keeps the
/// versions this run is answered with (L2-019).
/// </summary>
internal sealed class ConditionalClient(IPoliteHttpClient http, IReadOnlyDictionary<string, PageVersion> saved) : IPoliteHttpClient
{
    private readonly Dictionary<string, PageVersion> answered = [];

    /// <summary>True if any address answered 304 Not Modified.</summary>
    public bool NotModified { get; private set; }

    public IReadOnlyDictionary<string, PageVersion> Versions => answered;

    public async Task<FetchResult> FetchAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        var address = request.Url.AbsoluteUri;
        var headers = new Dictionary<string, string>(request.Headers, StringComparer.OrdinalIgnoreCase);
        if (saved.TryGetValue(address, out var version))
        {
            if (version.ETag is { } etag)
            {
                headers.TryAdd("If-None-Match", etag);
            }

            if (version.LastModified is { } date)
            {
                headers.TryAdd("If-Modified-Since", date);
            }
        }

        var result = await http.FetchAsync(request with { Headers = headers }, cancellationToken);
        if (result.NotModified)
        {
            NotModified = true;
            if (version is not null)
            {
                answered[address] = version;
            }
        }
        else
        {
            var etag = result.Headers.GetValueOrDefault("ETag");
            var date = result.Headers.GetValueOrDefault("Last-Modified");
            if (etag is not null || date is not null)
            {
                answered[address] = new PageVersion(etag, date);
            }
        }

        return result;
    }
}
