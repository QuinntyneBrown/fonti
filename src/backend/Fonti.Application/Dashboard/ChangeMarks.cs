using Fonti.Application.Campaigns;
using Fonti.Application.Runs;
using Fonti.Application.Sources;

namespace Fonti.Application.Dashboard;

/// <summary>A short mark for each kind of thing a screen shows. When a mark changes, so did something of that kind.</summary>
public sealed record Marks(string Sources, string Jobs, string Campaigns);

/// <summary>
/// Reads the catalog for the marks that the live stream compares (L2-057). It reads the catalog
/// rather than listening inside the process, so that it also sees changes a fonti command in
/// another terminal makes.
/// </summary>
public sealed class ChangeMarks(ISourceStore sources, IRunStore runs, ICampaignStore campaigns, JobQueue queue)
{
    public async Task<Marks> ReadAsync(CancellationToken cancellationToken)
    {
        var all = await sources.ListAsync(new SourceFilter(), cancellationToken);
        var recent = await runs.ListAsync(new RunFilter { Limit = 50 }, cancellationToken);
        var active = await runs.ListAsync(new RunFilter { Results = [Domain.Runs.RunResult.Running, Domain.Runs.RunResult.Queued], Limit = 1_000 }, cancellationToken);
        var everyCampaign = await campaigns.ListAsync(cancellationToken);
        return new Marks(
            Join(all.Select(s => $"{s.Source.Number}:{s.Source.State}:{s.Source.Attention}:{s.Source.LastRunAt?.ToUnixTimeMilliseconds()}:{s.Source.EveryMinutes}:{s.LastRun}:{Owner(s.Source)}")),
            Join(recent.Concat(active).Select(r => $"{r.Number}:{r.Result}:{r.Count}").Concat(queue.Queued.Select(q => $"q:{q.SourceId}"))),
            Join(everyCampaign.Select(c => $"{c.Number}:{c.State}:{c.StepsDone}:{c.StopRequested}:{c.WaitingUntil?.ToUnixTimeMilliseconds()}:{c.EventsWritten}")));
    }

    /// <summary>The owner's marks, so that a mark set in another tab or terminal shows (L2-063).</summary>
    private static string Owner(Domain.Sources.Source source) =>
        $"{source.Favourite}:{source.Rating}:{string.Join(',', source.Tags)}:{source.Visibility}:{source.Troubleshooting}:{source.SnoozedUntil?.ToUnixTimeMilliseconds()}:{source.NoteChangedAt?.ToUnixTimeMilliseconds()}:{source.ScoreSetTo}:{source.TroubleshootingLog.Count}";

    private static string Join(IEnumerable<string> parts) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join('|', parts))));
}
