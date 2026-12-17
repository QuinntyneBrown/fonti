using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Application.Adapters;

/// <summary>Reads a source with adapter code that was built and checked.</summary>
public interface IAdapterReader
{
    IAsyncEnumerable<SourceItem> ReadAsync(Source source, AdapterProgress? cursor, IPoliteHttpClient http, CancellationToken cancellationToken);
}

/// <summary>Adapter code that was compiled and checked (L2-030).</summary>
/// <param name="Problems">Why the code was refused: compiler errors or calls an adapter may not make. Empty if it was built.</param>
/// <param name="Reader">Runs the code, if it was built.</param>
public sealed record BuiltAdapter(IReadOnlyList<string> Problems, IAdapterReader? Reader);

/// <summary>Adapter code that the agent wrote, and the items it says the code finds in the fixture.</summary>
public sealed record WrittenAdapter(string Code, IReadOnlyList<SourceItem> Expected);

/// <summary>What the agent needs to write an adapter, and what was wrong with its last try.</summary>
public sealed record AdapterBrief(Source Source, Fixture Fixture, WrittenAdapter? LastTry, IReadOnlyList<string> Problems);

/// <summary>The agent that writes adapters (L2-013).</summary>
public interface IAdapterWriter
{
    /// <returns>The code and its expected items, or null if the model gave none.</returns>
    Task<WrittenAdapter?> WriteAsync(AdapterBrief brief, CancellationToken cancellationToken);
}
