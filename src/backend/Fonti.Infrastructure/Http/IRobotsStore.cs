namespace Fonti.Infrastructure.Http;

/// <summary>A host's robots.txt as it was fetched. An empty text allows everything.</summary>
public sealed record RobotsFile(string Origin, string Text, DateTimeOffset FetchedAt);

/// <summary>Keeps robots.txt files between runs (L2-023).</summary>
public interface IRobotsStore
{
    Task<RobotsFile?> FindAsync(string origin, CancellationToken cancellationToken);

    Task SaveAsync(RobotsFile file, CancellationToken cancellationToken);
}
