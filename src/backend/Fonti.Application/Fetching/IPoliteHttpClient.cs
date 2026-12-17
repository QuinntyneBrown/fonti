namespace Fonti.Application.Fetching;

/// <summary>The only way Fonti reads a source. Nothing else may open a connection to one.</summary>
public interface IPoliteHttpClient
{
    /// <summary>Reads one address, or throws a <see cref="FetchException"/> that says why it could not.</summary>
    Task<FetchResult> FetchAsync(FetchRequest request, CancellationToken cancellationToken);
}
