using Fonti.Application.Profiles;
using Fonti.Domain;
using Fonti.Domain.Tags;

namespace Fonti.Application.Tags;

/// <summary>What GET /api/tagged was asked, as the address wrote it.</summary>
/// <param name="Has">The IDs of the tags a record must have, separated by commas.</param>
/// <param name="Not">The IDs of the tags to leave out.</param>
/// <param name="Match">"all", which is the default, or "any".</param>
/// <param name="Kinds">The record types whose rows are wanted, such as "source,job"; all three by default.</param>
public sealed record TagSearchRequest(string? Has, string? Not, string? Match, string? Search, string? Kinds, int Page);

/// <summary>A found record as Find by tag shows it.</summary>
public sealed record TaggedRecordView(
    string Kind, string Id, string Title, string Status, string? Context, int? Count, DateTimeOffset? At, bool Private, IReadOnlyList<RecordTagView> Tags);

/// <param name="Sources">The sources that match, whether or not sources were asked for; so with Jobs and Campaigns.</param>
/// <param name="Matching">The matching records of the kinds that were asked for.</param>
/// <param name="Empty">The catalog holds no record at all.</param>
public sealed record TaggedPage(
    int Sources, int Jobs, int Campaigns, int Matching, bool Empty, int Page, int Pages, IReadOnlyList<TaggedRecordView> Rows);

/// <summary>
/// Finds sources, job runs and campaigns by tag for Find by tag (L2-079). The kinds that were
/// asked for are laid end to end as one list, sources first, and a page of it is read.
/// </summary>
public sealed class TagSearch(IRecordFinder records, IProfileStore profiles)
{
    public const int PageSize = 50;
    public const string OneSide = "A tag can be needed or left out, not both.";
    public const string MatchRule = "Match is all or any.";
    public const string KindRule = "A record type is source, job or campaign.";

    private static readonly RecordKind[] Order = [RecordKind.Source, RecordKind.Job, RecordKind.Campaign];

    /// <exception cref="InvalidInputException">A tag ID is not a tag, a tag is on both sides, or the match or a record type is not one.</exception>
    public async Task<TaggedPage> FindAsync(TagSearchRequest request, CancellationToken cancellationToken)
    {
        var needed = Numbers(request.Has);
        var leftOut = Numbers(request.Not);
        if (needed.Intersect(leftOut).Any())
        {
            throw new InvalidInputException(OneSide);
        }

        var any = (request.Match ?? "").Trim() switch
        {
            "" or "all" => false,
            "any" => true,
            _ => throw new InvalidInputException(MatchRule),
        };
        var kinds = Kinds(request.Kinds);
        var chosen = needed.Concat(leftOut).ToList();
        if (chosen.Count > 0 && (await records.TagsAsync(chosen, cancellationToken)).Count != chosen.Count)
        {
            throw new InvalidInputException(TagCatalog.NoSuchTag);
        }

        var text = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var names = new Lazy<Task<Dictionary<string, string>>>(() => ProfileNamesAsync(cancellationToken));
        IReadOnlyList<string> titled = text is null
            ? []
            : [.. (await names.Value).Where(p => p.Value.Contains(text, StringComparison.OrdinalIgnoreCase)).Select(p => p.Key)];
        var query = new RecordQuery(TagCondition.Chosen(needed, leftOut, any), text, titled);

        var counts = await records.CountAsync(query, cancellationToken);
        var matching = kinds.Sum(counts.Of);
        var pages = Math.Max(1, (matching + PageSize - 1) / PageSize);
        var page = Math.Clamp(request.Page, 1, pages);
        var (skip, take) = ((page - 1) * PageSize, PageSize);
        List<FoundRecord> found = [];
        foreach (var kind in kinds)
        {
            // The part of this kind that falls on the page, if any.
            var here = counts.Of(kind);
            if (skip >= here)
            {
                skip -= here;
                continue;
            }

            found.AddRange(await records.ListAsync(query, kind, skip, take, cancellationToken));
            (skip, take) = (0, PageSize - found.Count);
            if (take <= 0)
            {
                break;
            }
        }

        var titles = found.Exists(r => r.Kind == RecordKind.Campaign) ? await names.Value : [];
        return new TaggedPage(
            counts.Sources, counts.Jobs, counts.Campaigns, matching, counts.Empty, page, pages,
            [.. found.Select(r => new TaggedRecordView(
                r.Kind.KebabName(), r.Id, r.Kind == RecordKind.Campaign ? titles.GetValueOrDefault(r.Title, r.Title) : r.Title, r.Status, r.Context, r.Count, r.At,
                r.Private, [.. r.Tags.Select(t => new RecordTagView(t.Id, t.Name, t.Colour.KebabName()))]))]);
    }

    /// <summary>Each profile's name by its ID. A profile whose file is broken is named by its ID.</summary>
    private async Task<Dictionary<string, string>> ProfileNamesAsync(CancellationToken cancellationToken) =>
        (await profiles.ReadAllAsync(cancellationToken)).ToDictionary(p => p.Id, p => p.Profile?.Name ?? p.Id);

    private static List<int> Numbers(string? ids) =>
        [.. Listed(ids).Select(id => Tag.NumberIn(id) ?? throw new InvalidInputException(TagCatalog.NoSuchTag)).Distinct()];

    /// <summary>The kinds asked for, in the order they are listed in: sources, jobs, campaigns.</summary>
    private static List<RecordKind> Kinds(string? kinds)
    {
        var names = EnumNames.All<RecordKind>();
        var asked = Listed(kinds);
        if (asked.Exists(k => !names.Contains(k, StringComparer.Ordinal)))
        {
            throw new InvalidInputException(KindRule);
        }

        return [.. Order.Where(kind => asked.Count == 0 || asked.Contains(kind.KebabName()))];
    }

    private static List<string> Listed(string? values) =>
        [.. (values ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}
