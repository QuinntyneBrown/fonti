using System.Globalization;
using System.Linq.Expressions;
using Fonti.Application.Tags;
using Fonti.Domain;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// Finds sources, job runs and campaigns by their tags in the catalog (L2-079). Each kind is one
/// query on its own table, filtered and paged by SQLite (L2-060), so no record shows twice.
/// </summary>
public sealed class CatalogRecordFinder(IDbContextFactory<CatalogContext> catalogs) : IRecordFinder
{
    private const string Escape = "\\";

    public async Task<IReadOnlyList<int>> TagsAsync(IReadOnlyCollection<int> numbers, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.Tags.AsNoTracking().Where(t => numbers.Contains(t.Number)).Select(t => t.Number).ToListAsync(cancellationToken);
    }

    public async Task<RecordCounts> CountAsync(RecordQuery query, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var sources = await Matching(catalog, RecordKind.Source, query).CountAsync(cancellationToken);
        var jobs = await Matching(catalog, RecordKind.Job, query).CountAsync(cancellationToken);
        var campaigns = await Matching(catalog, RecordKind.Campaign, query).CountAsync(cancellationToken);
        var empty = sources + jobs + campaigns == 0
            && !await catalog.Sources.AnyAsync(cancellationToken)
            && !await catalog.Runs.AnyAsync(r => r.Kind == RunKind.Job, cancellationToken)
            && !await catalog.Campaigns.AnyAsync(cancellationToken);
        return new RecordCounts(sources, jobs, campaigns, empty);
    }

    public async Task<IReadOnlyList<FoundRecord>> ListAsync(RecordQuery query, RecordKind kind, int skip, int take, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var matching = Matching(catalog, kind, query);
        var ordered = kind == RecordKind.Source ? matching.OrderBy(r => r.Named).ThenBy(r => r.Number) : matching.OrderByDescending(r => r.Number);
        var numbers = await ordered.Skip(skip).Take(take).Select(r => r.Number).ToListAsync(cancellationToken);
        if (numbers.Count == 0)
        {
            return [];
        }

        var shown = kind switch
        {
            RecordKind.Source => await SourcesAsync(catalog, numbers, cancellationToken),
            RecordKind.Job => await JobsAsync(catalog, numbers, cancellationToken),
            _ => await CampaignsAsync(catalog, numbers, cancellationToken),
        };
        var ids = numbers.Select(n => Id(kind, n)).ToList();
        var tags = (await TagConditionSql.Holders(catalog, kind).AsNoTracking()
                .Where(a => ids.Contains(a.RecordId))
                .OrderBy(a => a.Position).ThenBy(a => a.TagNumber)
                .Select(a => new { a.RecordId, a.Tag })
                .ToListAsync(cancellationToken))
            .ToLookup(a => a.RecordId, a => a.Tag);
        return [.. numbers.Select(n => shown[n]).Select(r => r with { Tags = [.. tags[r.Id]] })];
    }

    /// <summary>The records of one kind that the tags and the text keep.</summary>
    private static IQueryable<RecordRow> Matching(CatalogContext catalog, RecordKind kind, RecordQuery query)
    {
        var rows = (kind switch
        {
            RecordKind.Source => catalog.Sources.AsNoTracking().Select(s => new RecordRow { Number = s.Number, Named = s.Name }),
            RecordKind.Job => catalog.Runs.AsNoTracking().Where(r => r.Kind == RunKind.Job).Select(r => new RecordRow { Number = r.Number, Named = r.SourceId ?? "" }),
            _ => catalog.Campaigns.AsNoTracking().Select(c => new RecordRow { Number = c.Number, Named = c.ProfileId }),
        }).Where(TagConditionSql.Predicate(query.Tags, kind, catalog));
        if (query.Text is not { } text)
        {
            return rows;
        }

        // The text is in the record's title, or in the name of a tag the record holds.
        var like = $"%{text.Replace(Escape, Escape + Escape, StringComparison.Ordinal).Replace("%", Escape + "%", StringComparison.Ordinal).Replace("_", Escape + "_", StringComparison.Ordinal)}%";
        var tagged = TagConditionSql.Among(
            TagConditionSql.Holders(catalog, kind).Where(a => EF.Functions.Like(a.Tag.Name, like, Escape)).Select(a => TagConditionSql.NumberIn(a.RecordId)));
        var profiles = query.TitledProfiles;
        var titledSources = catalog.Sources.Where(s => EF.Functions.Like(s.Name, like, Escape)).Select(s => s.Number);
        Expression<Func<RecordRow, bool>> titled = kind switch
        {
            RecordKind.Source => row => EF.Functions.Like(row.Named, like, Escape),
            RecordKind.Job => row => row.Named != "" && titledSources.Contains(TagConditionSql.NumberIn(row.Named)),
            _ => row => profiles.Contains(row.Named),
        };
        return rows.Where(TagConditionSql.Both(titled, tagged, Expression.OrElse));
    }

    private static async Task<Dictionary<int, FoundRecord>> SourcesAsync(CatalogContext catalog, List<int> numbers, CancellationToken cancellationToken) =>
        (await catalog.Sources.AsNoTracking().Where(s => numbers.Contains(s.Number))
            .Select(s => new { s.Number, s.Name, s.EntryUrl, s.State, s.Attention, s.Visibility })
            .ToListAsync(cancellationToken))
        .ToDictionary(s => s.Number, s => new FoundRecord(
            RecordKind.Source, Id(RecordKind.Source, s.Number), s.Name, s.Attention is null ? s.State.KebabName() : "needs-attention", s.EntryUrl.AbsoluteUri, null, null,
            s.Visibility == Visibility.Private, []));

    private static async Task<Dictionary<int, FoundRecord>> JobsAsync(CatalogContext catalog, List<int> numbers, CancellationToken cancellationToken)
    {
        var runs = await catalog.Runs.AsNoTracking().Where(r => numbers.Contains(r.Number))
            .Select(r => new { r.Number, r.SourceId, r.Result, r.Count, r.Error, r.StartedAt })
            .ToListAsync(cancellationToken);
        var sources = runs.Select(r => NumberIn(r.SourceId)).OfType<int>().Distinct().ToList();
        var names = await catalog.Sources.AsNoTracking().Where(s => sources.Contains(s.Number))
            .ToDictionaryAsync(s => s.Number, s => s.Name, cancellationToken);
        // A run whose source is gone is named by its own ID.
        return runs.ToDictionary(r => r.Number, r => new FoundRecord(
            RecordKind.Job, Id(RecordKind.Job, r.Number), NumberIn(r.SourceId) is { } source && names.TryGetValue(source, out var name) ? name : Id(RecordKind.Job, r.Number),
            r.Result.KebabName(), r.Error, r.Count, r.StartedAt, false, []));
    }

    private static async Task<Dictionary<int, FoundRecord>> CampaignsAsync(CatalogContext catalog, List<int> numbers, CancellationToken cancellationToken) =>
        (await catalog.Campaigns.AsNoTracking().Where(c => numbers.Contains(c.Number))
            .Select(c => new { c.Number, c.ProfileId, c.State, c.StopRequested, c.WaitingUntil, c.CandidatesFound, c.StartedAt })
            .ToListAsync(cancellationToken))
        .ToDictionary(c => c.Number, c => new FoundRecord(
            RecordKind.Campaign, Id(RecordKind.Campaign, c.Number), c.ProfileId,
            c.State switch
            {
                CampaignState.Finished => "finished",
                CampaignState.Stopped => "stopped",
                _ when c.StopRequested => "stopping",
                _ when c.WaitingUntil is not null => "waiting",
                _ => "running",
            },
            string.Create(CultureInfo.InvariantCulture, $"Campaign {c.Number}"), c.CandidatesFound, c.StartedAt, false, []));

    /// <summary>The record's ID as the catalog writes it, such as src_0012.</summary>
    private static string Id(RecordKind kind, int number) => string.Create(CultureInfo.InvariantCulture, $"{Prefix(kind)}{number:0000}");

    private static string Prefix(RecordKind kind) => kind switch
    {
        RecordKind.Source => "src_",
        RecordKind.Job => "run_",
        _ => "cmp_",
    };

    private static int? NumberIn(string? id) =>
        id is { Length: > TagConditionSql.Prefix } && int.TryParse(id.AsSpan(TagConditionSql.Prefix), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}
