namespace Fonti.Application.Sources;

/// <summary>
/// A number that changes whenever anything writes to the catalog, from this process or another, such
/// as a fonti command in a terminal. Reading it costs next to nothing, so a cache can ask it each time.
/// </summary>
public interface ICatalogStamp
{
    Task<long> ReadAsync(CancellationToken cancellationToken);
}
