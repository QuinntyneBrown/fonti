namespace Fonti.Application.Fetching;

/// <summary>What a source answered. The body is complete and can be read more than once.</summary>
public sealed class FetchResult(Uri url, int status, IReadOnlyDictionary<string, string> headers, Stream body) : IAsyncDisposable
{
    /// <summary>The address that answered, after any redirects.</summary>
    public Uri Url { get; } = url;

    /// <summary>A success, or 304 when the request was conditional and nothing changed.</summary>
    public int Status { get; } = status;

    public bool NotModified => Status == 304;

    /// <summary>The response's headers, found without regard to case.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; } = headers;

    public Stream Body { get; } = body;

    public ValueTask DisposeAsync() => Body.DisposeAsync();
}
