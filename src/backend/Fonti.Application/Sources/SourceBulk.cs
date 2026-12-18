using System.Globalization;
using Fonti.Application.Adapters;
using Fonti.Application.Jobs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>
/// One action on several sources: those named, or every source the criteria match (L2-070).
/// </summary>
/// <param name="Action">Such as tag, visibility or reject: see <see cref="SourceBulk.Actions"/>.</param>
/// <param name="Value">The tag, visibility, collection, reason, rating, note or date the action needs.</param>
public sealed record BulkAction(IReadOnlyList<string>? Ids, string? Query, string Action, string? Value);

/// <param name="Changed">How many sources changed.</param>
/// <param name="Failed">Each source that could not change, with why.</param>
/// <param name="Undo">What puts the marks back, or null for an action that cannot be undone.</param>
public sealed record BulkResult(int Changed, IReadOnlyList<BulkFailure> Failed, BulkUndo? Undo);

public sealed record BulkFailure(string Id, string Name, string Reason);

/// <summary>The marks each source had, and a collection's sources, before an action (L2-070).</summary>
/// <param name="Field">The one mark the action changed, which is all that Undo puts back.</param>
public sealed record BulkUndo(IReadOnlyList<MarksBefore> Sources, CollectionBefore? Collection, MarkField? Field = null);

public sealed record MarksBefore(string Id, OwnerMarks Marks);

public sealed record CollectionBefore(string Id, IReadOnlyList<string> SourceIds);

/// <summary>Does one action on many sources in one save, and undoes the marks it changed.</summary>
public sealed class SourceBulk(ISourceStore sources, ICollectionStore collections, SourceViews views, IAdapters adapters, JobActions jobs, TimeProvider clock)
{
    public static readonly IReadOnlyList<string> Actions =
    [
        "favourite", "unfavourite", "rate", "tag", "untag", "note", "visibility", "collect", "uncollect",
        "flag", "unflag", "log", "snooze", "approve", "reject", "retire", "run",
    ];

    /// <exception cref="InvalidInputException">The action or its value is not one the rules take; nothing changed.</exception>
    public async Task<BulkResult> DoAsync(BulkAction action, CancellationToken cancellationToken)
    {
        if (!Actions.Contains(action.Action))
        {
            throw new InvalidInputException($"No such action. Use {string.Join(", ", Actions)}.");
        }

        IReadOnlyList<string> ids = action.Ids is { Count: > 0 } named ? [.. named.Distinct()]
            : action.Query is not null ? [.. (await views.MatchAsync(SourceCriteria.Parse(action.Query), cancellationToken)).Select(s => s.Source.Id)]
            : throw new InvalidInputException("Choose the sources: their IDs, or the search and filters that match them.");
        var now = clock.GetUtcNow();
        var value = action.Value?.Trim();

        if (action.Action is "collect" or "uncollect")
        {
            return await CollectAsync(ids, action.Action == "collect", value, cancellationToken);
        }

        if (action.Action == "run")
        {
            return await RunAsync(ids, cancellationToken);
        }

        Func<Source, string?> change = action.Action switch
        {
            "favourite" => s => Do(() => s.MarkFavourite(true)),
            "unfavourite" => s => Do(() => s.MarkFavourite(false)),
            "rate" => Rating(value) is var stars ? s => s.Rate(stars) : null!,
            "tag" => Tag(value) is var tag ? s => s.Tag(tag) : null!,
            "untag" => Tag(value) is var gone ? s => s.Untag(gone) : null!,
            "note" => s => s.WriteNote(action.Value, now),
            "visibility" => Visible(value) is var visibility ? s => Do(() => s.SetVisibility(visibility)) : null!,
            "flag" => s => Do(() => s.Flag(value, now)),
            "unflag" => s => Do(s.Unflag),
            "log" => s => s.LogTry(value ?? "", now),
            "snooze" => Date(value) is var until ? s => Do(() => s.Snooze(until)) : null!,
            "approve" => Terms(value) is var terms ? s => s.Approve(terms, now) ?? s.UseAdapter(adapters.For(s)?.Id) : null!,
            "reject" => string.IsNullOrEmpty(value) ? throw new InvalidInputException("Give a reason for rejecting these sources.") : s => s.Reject(value, now),
            "retire" => s => s.Retire(now),
            _ => throw new InvalidInputException("No such action."),
        };

        MarkField? field = action.Action switch
        {
            "favourite" or "unfavourite" => MarkField.Favourite,
            "rate" => MarkField.Rating,
            "tag" or "untag" => MarkField.Tags,
            "visibility" => MarkField.Visibility,
            "flag" or "unflag" => MarkField.Troubleshooting,
            "snooze" => MarkField.Snooze,
            _ => null,
        };
        var undoable = field is not null;
        var before = new List<MarksBefore>();
        var failed = await sources.ChangeManyAsync(
            ids,
            source =>
            {
                var marks = source.Marks;
                var refusal = change(source);
                if (refusal is null && undoable)
                {
                    before.Add(new MarksBefore(source.Id, marks));
                }

                return refusal;
            },
            cancellationToken);
        return await ResultAsync(ids, failed, undoable ? new BulkUndo(before, null, field) : null, cancellationToken);
    }

    /// <summary>Puts back the marks and the collection that an action changed (L2-070).</summary>
    public async Task UndoAsync(BulkUndo undo, CancellationToken cancellationToken)
    {
        if (undo.Field is { } field)
        {
            var marks = undo.Sources.ToDictionary(s => s.Id, s => s.Marks);
            await sources.ChangeManyAsync([.. marks.Keys], source => Do(() => source.Restore(marks[source.Id], field)), cancellationToken);
        }
        if (undo.Collection is { } collection)
        {
            await collections.ChangeAsync(
                collection.Id,
                c =>
                {
                    c.Remove(c.SourceIds.ToList());
                    c.Add(collection.SourceIds);
                },
                cancellationToken);
        }
    }

    /// <summary>Keeps one of a set of possible duplicates and rejects the others (L2-075).</summary>
    public async Task<BulkResult> KeepAsync(string kept, IReadOnlyList<string> others, CancellationToken cancellationToken)
    {
        if (await sources.FindAsync(kept, cancellationToken) is null)
        {
            throw new SourceNotFoundException();
        }

        var now = clock.GetUtcNow();
        var rest = others.Where(id => id != kept).Distinct().ToList();
        var failed = await sources.ChangeManyAsync(rest, s => s.Reject($"Duplicate of {kept}", now), cancellationToken);
        return await ResultAsync(rest, failed, null, cancellationToken);
    }

    private async Task<BulkResult> CollectAsync(IReadOnlyList<string> ids, bool add, string? collectionId, CancellationToken cancellationToken)
    {
        var all = await collections.ListAsync(cancellationToken);
        var collection = all.FirstOrDefault(c => c.Id == collectionId) ?? throw new InvalidInputException("No collection with that ID.");
        var known = (await sources.ListAsync(new SourceFilter(), cancellationToken)).Select(s => s.Source.Id).ToHashSet();
        var failed = ids.Where(id => !known.Contains(id)).ToDictionary(id => id, _ => "No source with that ID.");
        var before = new CollectionBefore(collection.Id, collection.SourceIds);
        var found = ids.Where(known.Contains).ToList();
        await collections.ChangeAsync(collection.Id, c => _ = add ? c.Add(found) : c.Remove(found), cancellationToken);
        return await ResultAsync(ids, failed, new BulkUndo([], before), cancellationToken);
    }

    private async Task<BulkResult> RunAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        var failed = new Dictionary<string, string>();
        foreach (var id in ids)
        {
            try
            {
                await jobs.RunAsync(id, clear: false, cancellationToken);
            }
            catch (Exception problem) when (problem is InvalidInputException or JobConflictException)
            {
                failed[id] = problem.Message;
            }
        }

        return await ResultAsync(ids, failed, null, cancellationToken);
    }

    private async Task<BulkResult> ResultAsync(IReadOnlyList<string> ids, IReadOnlyDictionary<string, string> failed, BulkUndo? undo, CancellationToken cancellationToken)
    {
        var names = failed.Count == 0 ? new Dictionary<string, string>()
            : (await sources.ListAsync(new SourceFilter(), cancellationToken)).ToDictionary(s => s.Source.Id, s => s.Source.Name);
        return new BulkResult(
            ids.Count - failed.Count,
            [.. failed.Select(f => new BulkFailure(f.Key, names.GetValueOrDefault(f.Key, f.Key), f.Value))],
            undo);
    }

    private static string? Do(Action change)
    {
        change();
        return null;
    }

    private static int? Rating(string? value) =>
        string.IsNullOrEmpty(value) || value == "none" ? null
        : int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var stars) && stars is >= 1 and <= 5 ? stars
        : throw new InvalidInputException("Rate it from 1 to 5 stars.");

    private static string Tag(string? value) => Source.TagNamed(value ?? "") ?? throw new InvalidInputException(Source.TagRule);

    private static Visibility Visible(string? value) =>
        Enum.GetValues<Visibility>().FirstOrDefault(v => SourceCriteria.NameOf(v).Equals(value, StringComparison.OrdinalIgnoreCase), (Visibility)(-1)) is var visibility && Enum.IsDefined(visibility)
            ? visibility
            : throw new InvalidInputException("Choose public, private or unknown.");

    private static DateTimeOffset? Date(string? value) =>
        string.IsNullOrEmpty(value) ? null
        : DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var until) ? until
        : throw new InvalidInputException("Give a date such as 2026-12-20.");

    private static TermsVerdict? Terms(string? value) =>
        string.IsNullOrEmpty(value) ? null
        : Enum.GetValues<TermsVerdict>().Where(t => t.ToString().Equals(value, StringComparison.OrdinalIgnoreCase)).Select(t => (TermsVerdict?)t).FirstOrDefault()
            ?? throw new InvalidInputException("Say what its terms say: allows, silent or forbids.");
}
