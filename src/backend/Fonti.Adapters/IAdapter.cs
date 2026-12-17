using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Adapters;

/// <summary>
/// Reads one kind of source and gives what it reads as items, one at a time (L2-011). An adapter
/// reaches the network only through <see cref="AdapterContext.Http"/>, and its tests fail if it
/// does anything else.
/// </summary>
public interface IAdapter
{
    AdapterInfo Describe();

    /// <exception cref="AdapterException">The source could not be read.</exception>
    IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, CancellationToken cancellationToken);
}

/// <summary>What an adapter gets for one run.</summary>
/// <param name="Url">The source's entry address.</param>
/// <param name="Config">The source's mapping, with every setting the adapter requires.</param>
/// <param name="Cursor">Where the last successful run stopped, if the adapter keeps one.</param>
/// <param name="Http">Applies robots.txt, the rate limits and the safety limits. The only way to the network.</param>
public sealed record AdapterContext(Uri Url, IReadOnlyDictionary<string, string> Config, string? Cursor, IPoliteHttpClient Http)
{
    /// <summary>
    /// Where this run stopped, for an adapter that can ask its source for what came after it. The
    /// next run gets it as <see cref="Cursor"/>, but only if this run read every item and the job succeeded.
    /// </summary>
    public string? NextCursor { get; set; }
}
