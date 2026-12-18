using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>A collection as the Sources screen lists it.</summary>
public sealed record CollectionLine(string Id, string Name, int Count);

/// <summary>A view as the Sources screen lists it: built in, or saved by the owner (L2-069).</summary>
public sealed record ViewLine(string Id, string Name, string Query, bool BuiltIn, int Count);

/// <summary>The owner's collections and saved views (L2-068, L2-069).</summary>
public sealed class SourceOrganiser(ICollectionStore collections, IViewStore views, SourceViews sources)
{
    /// <summary>The views every catalog has, which cannot be renamed or deleted.</summary>
    public static readonly IReadOnlyList<(string Id, string Name, string Query)> BuiltIn =
    [
        ("favourites", "Favourites", "favourite=true"),
        ("troubleshooting", "Needs troubleshooting", "troubleshooting=true"),
        ("failing", "Failing", "health=attention,failing"),
        ("review", "Awaiting review", "state=proposed"),
        ("private", "Private", "visibility=private"),
        ("undecided", "Awaiting a visibility decision", "visibility=unknown&access=signIn,apiKey"),
    ];

    public async Task<IReadOnlyList<CollectionLine>> CollectionsAsync(CancellationToken cancellationToken) =>
        [.. (await collections.ListAsync(cancellationToken)).Select(c => new CollectionLine(c.Id, c.Name, c.SourceIds.Count))];

    public async Task<CollectionLine> CreateCollectionAsync(string? name, CancellationToken cancellationToken)
    {
        var kept = await FreeCollectionNameAsync(name, null, cancellationToken);
        var added = await collections.AddAsync(new Collection(kept), cancellationToken);
        return new(added.Id, added.Name, 0);
    }

    public async Task<CollectionLine> RenameCollectionAsync(string id, string? name, CancellationToken cancellationToken)
    {
        var kept = await FreeCollectionNameAsync(name, id, cancellationToken);
        var changed = await collections.ChangeAsync(id, c => c.Rename(kept), cancellationToken) ?? throw new NotFoundException("No collection with that ID.");
        return new(changed.Id, changed.Name, changed.SourceIds.Count);
    }

    public async Task DeleteCollectionAsync(string id, CancellationToken cancellationToken)
    {
        if (!await collections.DeleteAsync(id, cancellationToken))
        {
            throw new NotFoundException("No collection with that ID.");
        }
    }

    public Task OrderCollectionsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken) => collections.OrderAsync(ids, cancellationToken);

    /// <summary>Moves sources within a collection (L2-068, L2-071).</summary>
    public async Task OrderCollectionAsync(string id, IReadOnlyList<string> sourceIds, CancellationToken cancellationToken)
    {
        if (await collections.ChangeAsync(id, c => c.Order(sourceIds), cancellationToken) is null)
        {
            throw new NotFoundException("No collection with that ID.");
        }
    }

    public async Task<IReadOnlyList<ViewLine>> ViewsAsync(CancellationToken cancellationToken)
    {
        var lines = new List<ViewLine>();
        foreach (var (id, name, query) in BuiltIn)
        {
            lines.Add(new(id, name, query, true, await sources.CountAsync(SourceCriteria.Parse(query), cancellationToken)));
        }

        foreach (var view in await views.ListAsync(cancellationToken))
        {
            lines.Add(new(view.Id, view.Name, view.Query, false, await CountAsync(view.Query, cancellationToken)));
        }

        return lines;
    }

    public async Task<ViewLine> SaveViewAsync(string? name, string? query, CancellationToken cancellationToken)
    {
        var kept = await FreeViewNameAsync(name, null, cancellationToken);
        var view = await views.AddAsync(new SavedView(kept, Query(query)), cancellationToken);
        return new(view.Id, view.Name, view.Query, false, await CountAsync(view.Query, cancellationToken));
    }

    public async Task<ViewLine> ChangeViewAsync(string id, string? name, string? query, CancellationToken cancellationToken)
    {
        NotBuiltIn(id);
        var kept = name is null ? null : await FreeViewNameAsync(name, id, cancellationToken);
        var shows = query is null ? null : Query(query);
        var view = await views.ChangeAsync(
            id,
            v =>
            {
                if (kept is not null)
                {
                    v.Rename(kept);
                }

                if (shows is not null)
                {
                    v.Show(shows);
                }
            },
            cancellationToken) ?? throw new NotFoundException("No view with that ID.");
        return new(view.Id, view.Name, view.Query, false, await CountAsync(view.Query, cancellationToken));
    }

    public async Task DeleteViewAsync(string id, CancellationToken cancellationToken)
    {
        NotBuiltIn(id);
        if (!await views.DeleteAsync(id, cancellationToken))
        {
            throw new NotFoundException("No view with that ID.");
        }
    }

    public Task OrderViewsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken) => views.OrderAsync(ids, cancellationToken);

    private static void NotBuiltIn(string id)
    {
        if (BuiltIn.Any(v => v.Id == id))
        {
            throw new InvalidInputException("A built-in view cannot be changed or deleted.");
        }
    }

    /// <summary>A view whose query no longer reads, such as one naming a deleted collection, holds nothing.</summary>
    private async Task<int> CountAsync(string query, CancellationToken cancellationToken)
    {
        try
        {
            return await sources.CountAsync(SourceCriteria.Parse(query), cancellationToken);
        }
        catch (InvalidInputException)
        {
            return 0;
        }
    }

    /// <summary>Checks that the query reads, and keeps it without its page.</summary>
    private static string Query(string? query)
    {
        var text = (query ?? "").TrimStart('?');
        if (text.Length > SavedView.LongestQuery)
        {
            throw new InvalidInputException("That view is too long to save.");
        }

        SourceCriteria.Parse(text);
        return string.Join('&', text.Split('&', StringSplitOptions.RemoveEmptyEntries).Where(pair => !pair.StartsWith("page=", StringComparison.Ordinal)));
    }

    private async Task<string> FreeCollectionNameAsync(string? name, string? id, CancellationToken cancellationToken)
    {
        var kept = Collection.NameOf(name) ?? throw new InvalidInputException(Collection.NameRule);
        if ((await collections.ListAsync(cancellationToken)).Any(c => c.Id != id && c.Name.Equals(kept, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidInputException($"There is already a collection called {kept}.");
        }

        return kept;
    }

    private async Task<string> FreeViewNameAsync(string? name, string? id, CancellationToken cancellationToken)
    {
        var kept = Collection.NameOf(name) ?? throw new InvalidInputException(Collection.NameRule);
        if (BuiltIn.Any(v => v.Name.Equals(kept, StringComparison.OrdinalIgnoreCase))
            || (await views.ListAsync(cancellationToken)).Any(v => v.Id != id && v.Name.Equals(kept, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidInputException($"There is already a view called {kept}.");
        }

        return kept;
    }
}
