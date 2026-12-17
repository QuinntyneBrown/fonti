using System.Runtime.CompilerServices;
using Fonti.Adapters.BuiltIn;
using Fonti.Adapters.Generated;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Adapters;

/// <summary>
/// Every adapter registered, and the generated ones in the data folder. One registered later takes
/// the place of one with the same ID or type.
/// </summary>
public sealed class AdapterSet(IEnumerable<IAdapter> registered, IFixtureStore files, AdapterCompiler compiler) : IAdapters
{
    private static readonly AdapterInfo Generated = new(Source.GeneratedAdapter, "1.0.0", [], []);

    private readonly IReadOnlyList<(IAdapter Adapter, AdapterInfo Info)> adapters = [.. registered.Select(a => (a, a.Describe()))];

    public AdapterInfo? For(Source source) => source.Adapter == Source.GeneratedAdapter ? Generated : Find(source)?.Info;

    public BuiltAdapter Build(string code) => compiler.Build(code);

    public async IAsyncEnumerable<SourceItem> ReadAsync(
        Source source, AdapterProgress? cursor, IPoliteHttpClient http, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var reading = source.Adapter == Source.GeneratedAdapter
            ? (await GeneratedReaderAsync(source, cancellationToken)).ReadAsync(source, cursor, http, cancellationToken)
            : Read(Find(source)?.Adapter ?? throw new AdapterException("No adapter fits this source yet."), source, cursor, http, cancellationToken);
        await foreach (var item in reading.WithCancellation(cancellationToken))
        {
            yield return item;
        }
    }

    /// <summary>Runs one adapter, and refuses an item without a key (L2-011).</summary>
    internal static async IAsyncEnumerable<SourceItem> Read(
        IAdapter adapter, Source source, AdapterProgress? cursor, IPoliteHttpClient http, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var context = new AdapterContext(source.EntryUrl, source.Mapping, cursor?.Saved, http);
        await foreach (var item in adapter.ReadAsync(context, cancellationToken))
        {
            yield return string.IsNullOrWhiteSpace(item?.Key) ? throw new AdapterException("The adapter gave an item without a key.") : item;
        }

        // Only an adapter that read every item moves the cursor (L2-019).
        cursor?.Next = context.NextCursor ?? cursor.Saved;
        cursor?.Unreadable = context.Unreadable;
    }

    /// <summary>The generated code is checked again each time it is loaded, because the owner can edit it (L2-030).</summary>
    private async Task<IAdapterReader> GeneratedReaderAsync(Source source, CancellationToken cancellationToken)
    {
        var code = await files.LoadCodeAsync(source.Id, cancellationToken)
            ?? throw new AdapterException($"The generated adapter's code is missing. Generate it again: fonti adapter generate {source.Id}");
        var built = compiler.Build(code);
        return built.Reader ?? throw new AdapterException($"The generated adapter was refused. {string.Join(" ", built.Problems)}");
    }

    private (IAdapter Adapter, AdapterInfo Info)? Find(Source source) =>
        adapters.LastOrDefault(a => source.Adapter is { } id ? a.Info.Id == id : a.Info.Types.Contains(source.Type)) is { Adapter: not null } found
            ? found
            : null;
}

public static class AdapterServices
{
    /// <summary>Registers the adapters Fonti ships, and what builds generated ones.</summary>
    public static IServiceCollection AddFontiAdapters(this IServiceCollection services)
    {
        services.AddSingleton<IAdapter, FeedAdapter>();
        services.AddSingleton<IAdapter, JsonApiAdapter>();
        services.AddSingleton<IAdapter, CsvAdapter>();
        services.AddSingleton<IAdapter, SitemapAdapter>();
        services.AddSingleton<AdapterCompiler>();
        services.AddSingleton<IAdapters, AdapterSet>();
        return services;
    }
}
