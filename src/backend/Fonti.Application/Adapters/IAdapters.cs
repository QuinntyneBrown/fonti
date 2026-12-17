using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Application.Adapters;

/// <summary>Every adapter Fonti has: those it ships, and later those generated for a source.</summary>
public interface IAdapters
{
    /// <summary>The source's own adapter, or the built-in one for its type. Null if none fits.</summary>
    AdapterInfo? For(Source source);

    /// <summary>Reads the source with its adapter. Every item has a key.</summary>
    /// <param name="source">The source to read.</param>
    /// <param name="cursor">Where the last successful run stopped, if the adapter keeps one (L2-019).</param>
    /// <param name="http">The only way the adapter reaches the network.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <exception cref="AdapterException">No adapter fits, or the adapter could not read the source.</exception>
    /// <summary>Compiles adapter code and checks what it calls, without running it (L2-030).</summary>
    BuiltAdapter Build(string code);

    IAsyncEnumerable<SourceItem> ReadAsync(Source source, AdapterProgress? cursor, IPoliteHttpClient http, CancellationToken cancellationToken);
}
