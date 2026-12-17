namespace Fonti.Application.Sources;

/// <summary>Keeps sources in the catalog.</summary>
public interface ISourceStore
{
    /// <summary>The number of sources in each topic that has any, by the topic's slug.</summary>
    Task<IReadOnlyDictionary<string, int>> CountByTopicAsync(CancellationToken cancellationToken);
}
