using Fonti.Application.Campaigns;
using Fonti.Application.Profiles;
using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Dashboard;

/// <summary>What the dashboard shows (L2-053).</summary>
/// <param name="Today">The local date.</param>
public sealed record DashboardView(
    DateOnly Today,
    SourceCounts Sources,
    int JobsRunning,
    int JobsQueued,
    int EventsToday,
    IReadOnlyList<CampaignProgress> Campaigns,
    IReadOnlyList<RunLine> LastRuns);

/// <param name="AwaitingReview">Candidates that are proposed and not yet approved or rejected.</param>
public sealed record SourceCounts(int Total, int Approved, int AwaitingReview, int Rejected, int Retired, int NeedAttention);

/// <param name="Waiting">The day's budget is spent and it waits for the next day (L2-046).</param>
/// <param name="EndsAt">When it ends if it runs without a pause.</param>
public sealed record CampaignProgress(
    string Id, string ProfileId, string Name, bool Waiting, DateTimeOffset StartedAt, DateTimeOffset EndsAt, TimeSpan TimeLeft,
    int StepsDone, int Steps, string? Now, int CandidatesFound, int ApprovedByRule, int AwaitingReview, int EventsWritten);

/// <param name="Name">The source's name, or the topic for a discovery.</param>
public sealed record RunLine(
    string Id, RunKind Kind, string? SourceId, string Name, RunResult Result, DateTimeOffset StartedAt, DateTimeOffset? EndedAt,
    int Count, int LeftOut, string? Error);

public sealed class DashboardHandler(ISourceStore sources, IRunStore runs, ICampaignStore campaigns, IProfileStore profiles, TimeProvider clock)
{
    public const int LastRunCount = 10;

    public async Task<DashboardView> HandleAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetLocalNow();
        var midnight = new DateTimeOffset(now.Date, now.Offset);
        var all = await sources.ListAsync(new SourceFilter(), cancellationToken);
        var names = all.ToDictionary(s => s.Source.Id, s => s.Source.Name);
        var counts = new SourceCounts(
            all.Count,
            all.Count(s => s.Source.State == SourceState.Approved),
            all.Count(s => s.Source.State == SourceState.Proposed),
            all.Count(s => s.Source.State == SourceState.Rejected),
            all.Count(s => s.Source.State == SourceState.Retired),
            all.Count(s => s.Source.NeedsAttention));

        var active = await runs.ListAsync(new RunFilter { Kind = RunKind.Job, Results = [RunResult.Running, RunResult.Queued], Limit = 1_000 }, cancellationToken);
        var today = await runs.ListAsync(new RunFilter { Kind = RunKind.Job, StartedSince = midnight.ToUniversalTime(), Limit = 100_000 }, cancellationToken);
        var last = await runs.ListAsync(new RunFilter { Limit = LastRunCount }, cancellationToken);

        var running = new List<CampaignProgress>();
        foreach (var campaign in (await campaigns.ListAsync(cancellationToken)).Where(c => c.State == CampaignState.Running))
        {
            running.Add(await ProgressAsync(campaign, now, cancellationToken));
        }

        return new DashboardView(
            DateOnly.FromDateTime(now.Date),
            counts,
            active.Count(r => r.Result == RunResult.Running),
            active.Count(r => r.Result == RunResult.Queued),
            today.Where(r => r.Result == RunResult.Succeeded).Sum(r => r.Count),
            running,
            [.. last.Select(r => new RunLine(
                r.Id, r.Kind, r.SourceId, Name(r, names), r.Result, r.StartedAt, r.EndedAt, r.Count, r.LeftOut.Values.Sum(), r.Error))]);
    }

    private async Task<CampaignProgress> ProgressAsync(Campaign campaign, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Domain.Profiles.Profile? profile;
        try
        {
            profile = await profiles.LoadAsync(campaign.ProfileId, cancellationToken);
        }
        catch (FontiException)
        {
            // The profile was removed: the campaign still shows, by the profile's ID.
            profile = null;
        }

        var name = profile?.Name ?? campaign.ProfileId;

        var left = campaign.TimeLeft;
        var step = campaign.NextStep;
        return new CampaignProgress(
            campaign.Id, campaign.ProfileId, name, campaign.WaitingUntil is not null, campaign.StartedAt, now + left, left,
            campaign.StepsDone, campaign.Plan.Count, step is null ? null : $"{profile?.Categories.FirstOrDefault(c => c.Id == step.Category)?.Name ?? step.Category} · {step.Municipality}",
            campaign.CandidatesFound, campaign.ApprovedByRule, campaign.AwaitingReview, campaign.EventsWritten);
    }

    private static string Name(Run run, Dictionary<string, string> names)
    {
        var source = run.SourceId is { } id ? names.GetValueOrDefault(id, id) : null;
        return run.Kind switch
        {
            RunKind.Import => $"Import · {source ?? run.Topic ?? "events"}",
            _ when source is not null => source,
            _ => $"{run.Kind} · {run.Topic}",
        };
    }
}
