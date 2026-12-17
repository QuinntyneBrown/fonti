using System.Runtime.CompilerServices;
using Fonti.Adapters.BuiltIn;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Adapters;

/// <summary>Every adapter registered. One registered later takes the place of one with the same ID or type.</summary>
public sealed class AdapterSet(IEnumerable<IAdapter> registered) : IAdapters
{
    private readonly IReadOnlyList<(IAdapter Adapter, AdapterInfo Info)> adapters = [.. registered.Select(a => (a, a.Describe()))];

    public AdapterInfo? For(Source source) => Find(source)?.Info;

    public async IAsyncEnumerable<SourceItem> ReadAsync(
        Source source, string? cursor, IPoliteHttpClient http, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var adapter = Find(source)?.Adapter ?? throw new AdapterException("No adapter fits this source yet.");
        var context = new AdapterContext(source.EntryUrl, source.Mapping, cursor, http);
        await foreach (var item in adapter.ReadAsync(context, cancellationToken))
        {
            yield return string.IsNullOrWhiteSpace(item?.Key) ? throw new AdapterException("The adapter gave an item without a key.") : item;
        }
    }

    private (IAdapter Adapter, AdapterInfo Info)? Find(Source source) =>
        adapters.LastOrDefault(a => source.Adapter is { } id ? a.Info.Id == id : a.Info.Types.Contains(source.Type)) is { Adapter: not null } found
            ? found
            : null;
}

public static class AdapterServices
{
    /// <summary>Registers the adapters Fonti ships.</summary>
    public static IServiceCollection AddFontiAdapters(this IServiceCollection services)
    {
        services.AddSingleton<IAdapter, FeedAdapter>();
        services.AddSingleton<IAdapter, JsonApiAdapter>();
        services.AddSingleton<IAdapter, CsvAdapter>();
        services.AddSingleton<IAdapter, SitemapAdapter>();
        services.AddSingleton<IAdapters, AdapterSet>();
        return services;
    }
}
