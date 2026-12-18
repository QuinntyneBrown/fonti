using Fonti.Application.Campaigns;
using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain;
using Fonti.Domain.Tags;

namespace Fonti.Application.Tags;

/// <summary>A tag as the tag list shows it, with how many records hold it.</summary>
public sealed record TagView(
    string Id, string Name, string Colour, string? Description, string CreatedBy, DateTimeOffset? CreatedAt, int Sources, int Jobs, int Campaigns);

/// <summary>A tag as it shows on a record.</summary>
public sealed record RecordTagView(string Id, string Name, string Colour);

/// <summary>
/// Reads the tag catalog, and reads and changes the tags of one source, job run or campaign (L2-077).
/// A tag on one record marks no other: not a run's source, nor the campaign that ran it.
/// </summary>
public sealed class RecordTags(ITagStore tags, ISourceStore sources, IRunStore runs, ICampaignStore campaigns)
{
    public async Task<IReadOnlyList<TagView>> ListAsync(CancellationToken cancellationToken) =>
        [.. (await tags.ListAsync(cancellationToken)).Select(use => new TagView(
            use.Tag.Id, use.Tag.Name, use.Tag.Colour.KebabName(), use.Tag.Description, use.Tag.CreatedBy, use.Tag.CreatedAt,
            use.Sources, use.Jobs, use.Campaigns))];

    /// <exception cref="NotFoundException">There is no such kind of record, or no record with that ID.</exception>
    public async Task<IReadOnlyList<RecordTagView>> OfAsync(string kind, string id, CancellationToken cancellationToken)
    {
        var record = await FindAsync(kind, id, cancellationToken);
        return await ShowAsync(record, cancellationToken);
    }

    /// <exception cref="InvalidInputException">The name breaks the rule, or the record has as many tags as it can hold.</exception>
    /// <exception cref="NotFoundException">There is no such kind of record, or no record with that ID.</exception>
    public async Task<IReadOnlyList<RecordTagView>> AddAsync(string kind, string id, string? name, CancellationToken cancellationToken)
    {
        var kept = Tag.NameOf(name ?? "") ?? throw new InvalidInputException(Tag.NameRule);
        var record = await FindAsync(kind, id, cancellationToken);
        if (await tags.AssignAsync(record.Kind, record.Id, kept, cancellationToken) is { } refusal)
        {
            throw new InvalidInputException(refusal);
        }

        return await ShowAsync(record, cancellationToken);
    }

    /// <summary>Takes a tag off the record. One it does not hold changes nothing.</summary>
    /// <exception cref="NotFoundException">There is no such kind of record, or no record with that ID.</exception>
    public async Task<IReadOnlyList<RecordTagView>> RemoveAsync(string kind, string id, string tagId, CancellationToken cancellationToken)
    {
        var record = await FindAsync(kind, id, cancellationToken);
        if (Tag.NumberIn(tagId) is { } number)
        {
            await tags.UnassignAsync(record.Kind, record.Id, number, cancellationToken);
        }

        return await ShowAsync(record, cancellationToken);
    }

    private async Task<IReadOnlyList<RecordTagView>> ShowAsync((RecordKind Kind, string Id) record, CancellationToken cancellationToken) =>
        [.. (await tags.OfAsync(record.Kind, record.Id, cancellationToken)).Select(t => new RecordTagView(t.Id, t.Name, t.Colour.KebabName()))];

    /// <summary>The record's kind and its ID as the catalog writes it, once it is known to be there.</summary>
    private async Task<(RecordKind Kind, string Id)> FindAsync(string kind, string id, CancellationToken cancellationToken)
    {
        var kinds = EnumNames.All<RecordKind>();
        if (!kinds.Contains(kind, StringComparer.Ordinal))
        {
            throw new NotFoundException($"Tags go on a {string.Join(", a ", kinds.SkipLast(1))} or a {kinds[^1]}.");
        }

        var found = EnumNames.Parse<RecordKind>(kind);
        var kept = found switch
        {
            RecordKind.Source => (await sources.FindAsync(id, cancellationToken))?.Id,
            RecordKind.Job => (await runs.FindAsync(id, cancellationToken))?.Id,
            _ => (await campaigns.FindAsync(id, cancellationToken))?.Id,
        };
        return kept is null ? throw new NotFoundException($"No {kind} with that ID.") : (found, kept);
    }
}
