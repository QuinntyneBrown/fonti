using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>Keeps the owner's collections in the catalog (L2-068).</summary>
public interface ICollectionStore
{
    /// <summary>Every collection, in the owner's order.</summary>
    Task<IReadOnlyList<Collection>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Adds a collection at the end of the list.</summary>
    Task<Collection> AddAsync(Collection collection, CancellationToken cancellationToken);

    /// <returns>The changed collection, or null if there is none with that ID.</returns>
    Task<Collection?> ChangeAsync(string id, Action<Collection> change, CancellationToken cancellationToken);

    /// <returns>False if there was none with that ID.</returns>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken);

    /// <summary>Puts the collections named first, in that order, and the rest after them as they were.</summary>
    Task OrderAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken);
}

/// <summary>Keeps the owner's saved views in the catalog (L2-069).</summary>
public interface IViewStore
{
    /// <summary>Every saved view, in the owner's order.</summary>
    Task<IReadOnlyList<SavedView>> ListAsync(CancellationToken cancellationToken);

    Task<SavedView> AddAsync(SavedView view, CancellationToken cancellationToken);

    /// <returns>The changed view, or null if there is none with that ID.</returns>
    Task<SavedView?> ChangeAsync(string id, Action<SavedView> change, CancellationToken cancellationToken);

    /// <returns>False if there was none with that ID.</returns>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken);

    Task OrderAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken);
}
