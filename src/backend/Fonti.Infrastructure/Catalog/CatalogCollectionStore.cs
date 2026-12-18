using Fonti.Application.Sources;
using Fonti.Domain.Sources;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>Keeps the owner's collections in the catalog.</summary>
public sealed class CatalogCollectionStore(IDbContextFactory<CatalogContext> catalogs) : ICollectionStore
{
    public async Task<IReadOnlyList<Collection>> ListAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.Collections.AsNoTracking().OrderBy(c => c.Position).ThenBy(c => c.Number).ToListAsync(cancellationToken);
    }

    public async Task<Collection> AddAsync(Collection collection, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        collection.Position = (await catalog.Collections.MaxAsync(c => (int?)c.Position, cancellationToken) ?? -1) + 1;
        catalog.Collections.Add(collection);
        await catalog.SaveChangesAsync(cancellationToken);
        return collection;
    }

    public async Task<Collection?> ChangeAsync(string id, Action<Collection> change, CancellationToken cancellationToken)
    {
        if (Collection.NumberIn(id) is not { } number)
        {
            return null;
        }

        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (await catalog.Collections.SingleOrDefaultAsync(c => c.Number == number, cancellationToken) is not { } collection)
        {
            return null;
        }

        change(collection);
        await catalog.SaveChangesAsync(cancellationToken);
        return collection;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (Collection.NumberIn(id) is not { } number || await catalog.Collections.SingleOrDefaultAsync(c => c.Number == number, cancellationToken) is not { } collection)
        {
            return false;
        }

        catalog.Collections.Remove(collection);
        await catalog.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task OrderAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var all = await catalog.Collections.OrderBy(c => c.Position).ThenBy(c => c.Number).ToListAsync(cancellationToken);
        var ordered = ids.Select(id => all.FirstOrDefault(c => c.Id == id)).OfType<Collection>().Distinct().ToList();
        foreach (var (collection, position) in ordered.Concat(all.Except(ordered)).Select((c, i) => (c, i)))
        {
            collection.Position = position;
        }

        await catalog.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>Keeps the owner's saved views in the catalog.</summary>
public sealed class CatalogViewStore(IDbContextFactory<CatalogContext> catalogs) : IViewStore
{
    public async Task<IReadOnlyList<SavedView>> ListAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.SavedViews.AsNoTracking().OrderBy(v => v.Position).ThenBy(v => v.Number).ToListAsync(cancellationToken);
    }

    public async Task<SavedView> AddAsync(SavedView view, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        view.Position = (await catalog.SavedViews.MaxAsync(v => (int?)v.Position, cancellationToken) ?? -1) + 1;
        catalog.SavedViews.Add(view);
        await catalog.SaveChangesAsync(cancellationToken);
        return view;
    }

    public async Task<SavedView?> ChangeAsync(string id, Action<SavedView> change, CancellationToken cancellationToken)
    {
        if (SavedView.NumberIn(id) is not { } number)
        {
            return null;
        }

        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (await catalog.SavedViews.SingleOrDefaultAsync(v => v.Number == number, cancellationToken) is not { } view)
        {
            return null;
        }

        change(view);
        await catalog.SaveChangesAsync(cancellationToken);
        return view;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (SavedView.NumberIn(id) is not { } number || await catalog.SavedViews.SingleOrDefaultAsync(v => v.Number == number, cancellationToken) is not { } view)
        {
            return false;
        }

        catalog.SavedViews.Remove(view);
        await catalog.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task OrderAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var all = await catalog.SavedViews.OrderBy(v => v.Position).ThenBy(v => v.Number).ToListAsync(cancellationToken);
        var ordered = ids.Select(id => all.FirstOrDefault(v => v.Id == id)).OfType<SavedView>().Distinct().ToList();
        foreach (var (view, position) in ordered.Concat(all.Except(ordered)).Select((v, i) => (v, i)))
        {
            view.Position = position;
        }

        await catalog.SaveChangesAsync(cancellationToken);
    }
}
