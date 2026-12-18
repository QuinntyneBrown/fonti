using System.Linq.Expressions;
using Fonti.Domain;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// Turns what a query asks of a record's title and status (L2-081) into predicates that SQLite
/// runs. Whatever was typed is a parameter of the query, never a part of its text.
/// </summary>
internal static class RecordFieldSql
{
    private const string Escape = "\\";

    /// <summary>A LIKE pattern in which the text means itself: it is the whole value, or anywhere in it.</summary>
    public static string Like(string text, bool whole)
    {
        var literal = text.Replace(Escape, Escape + Escape, StringComparison.Ordinal).Replace("%", Escape + "%", StringComparison.Ordinal).Replace("_", Escape + "_", StringComparison.Ordinal);
        return whole ? literal : $"%{literal}%";
    }

    /// <summary>
    /// The record's title is the text, or contains it: a source's name, the name of a job's source,
    /// or the name of a campaign's profile, which is a file and so is matched here.
    /// </summary>
    /// <param name="profileNames">Each profile's name by its ID.</param>
    public static Expression<Func<RecordRow, bool>> Titled(CatalogContext catalog, RecordKind kind, Titled title, IReadOnlyDictionary<string, string> profileNames)
    {
        var like = Like(title.Text, title.Whole);
        switch (kind)
        {
            case RecordKind.Source:
                return row => EF.Functions.Like(row.Named, like, Escape);
            case RecordKind.Job:
                var sources = catalog.Sources.Where(s => EF.Functions.Like(s.Name, like, Escape)).Select(s => s.Number);
                return row => row.Named != "" && sources.Contains(TagConditionSql.NumberIn(row.Named));
            default:
                var profiles = profileNames.Where(p => title.Holds(p.Value)).Select(p => p.Key).ToList();
                return row => profiles.Contains(row.Named);
        }
    }

    /// <summary>A record of this kind can have a status that the text names.</summary>
    public static bool Names(RecordKind kind, InStatus status) => kind switch
    {
        RecordKind.Source => status.Holds(NeedsAttention) || EnumNames.All<SourceState>().Any(status.Holds),
        RecordKind.Job => EnumNames.All<RunResult>().Any(status.Holds),
        _ => CampaignStatuses.Any(status.Holds),
    };

    public const string NeedsAttention = "needs-attention";

    private static readonly string[] CampaignStatuses = ["finished", "stopped", "stopping", "waiting", "running"];

    /// <summary>
    /// The record's status is one the text names. A status is what <see cref="CatalogRecordFinder"/>
    /// shows: a source that needs attention says so in place of its state, and a running campaign
    /// is stopping, waiting or running.
    /// </summary>
    public static Expression<Func<RecordRow, bool>> InStatus(CatalogContext catalog, RecordKind kind, InStatus status)
    {
        switch (kind)
        {
            case RecordKind.Source:
                var attention = status.Holds(NeedsAttention);
                var states = Enum.GetValues<SourceState>().Where(s => status.Holds(s.KebabName())).ToList();
                return TagConditionSql.Among(catalog.Sources
                    .Where(s => (attention && s.Attention != null) || (s.Attention == null && states.Contains(s.State)))
                    .Select(s => s.Number));
            case RecordKind.Job:
                var results = Enum.GetValues<RunResult>().Where(r => status.Holds(r.KebabName())).ToList();
                return TagConditionSql.Among(catalog.Runs.Where(r => r.Kind == RunKind.Job && results.Contains(r.Result)).Select(r => r.Number));
            default:
                var (finished, stopped, stopping, waiting, running) =
                    (status.Holds("finished"), status.Holds("stopped"), status.Holds("stopping"), status.Holds("waiting"), status.Holds("running"));
                return TagConditionSql.Among(catalog.Campaigns
                    .Where(c => (finished && c.State == CampaignState.Finished)
                        || (stopped && c.State == CampaignState.Stopped)
                        || (c.State == CampaignState.Running
                            && ((stopping && c.StopRequested)
                                || (!c.StopRequested && ((waiting && c.WaitingUntil != null) || (running && c.WaitingUntil == null))))))
                    .Select(c => c.Number));
        }
    }
}
