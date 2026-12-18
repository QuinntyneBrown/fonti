using Fonti.Application.Discovery;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Profiles;
using Fonti.Domain.Sources;

namespace Fonti.Application.Campaigns;

/// <summary>
/// A step searches for its query with the limits of L2-004, saving and checking what it finds, then
/// sets up each source approved by rule so that it collects without the owner (L2-047).
/// </summary>
public sealed class DiscoveryStep(DiscoverSourcesHandler discovery, OnboardSourceHandler onboarding) : ICampaignStep
{
    public async Task<StepOutcome> RunAsync(Profile profile, CampaignStep step, CancellationToken cancellationToken)
    {
        var category = profile.Categories.First(c => c.Id == step.Category);
        var report = await discovery.HandleAsync(new DiscoverSources
        {
            ProfileId = profile.Id,
            Search = new DiscoverySearch(step.Query, $"{category.Name} from this kind of organisation: {step.Organisation}"),
        }, cancellationToken);
        if (report.Run.NeedsSetup)
        {
            throw new SetupException(report.Run.Error!);
        }

        // Also a source approved in a step that the budget cut short, found again now.
        var ready = report.Added.Concat(report.AlreadyKnown)
            .Where(s => s is { State: SourceState.Approved, ApprovedBy: ApprovedBy.Rule, Every: null, LastSucceededAt: null, NeedsAttention: false })
            .DistinctBy(s => s.Id);
        int working = 0, jobs = 0, events = 0;
        List<string> problems = [];
        foreach (var source in ready)
        {
            Onboarded onboarded;
            try
            {
                onboarded = await onboarding.HandleAsync(source.Id, profile, cancellationToken);
            }
            catch (BudgetSpentException)
            {
                // The step runs again when the budget is back, and sets this source up then.
                break;
            }

            working += onboarded.WorkingAdapter ? 1 : 0;
            jobs += onboarded.JobRan ? 1 : 0;
            events += onboarded.Events;
            if (onboarded.Problem is { } problem)
            {
                problems.Add(problem);
            }
        }

        return new StepOutcome(
            CandidatesFound: report.Added.Count,
            ApprovedByRule: report.Added.Count(s => s.State == SourceState.Approved),
            AwaitingReview: report.Added.Count(s => s.State == SourceState.Proposed),
            WorkingAdapters: working,
            JobsRun: jobs,
            EventsWritten: events,
            Failure: report.Run.Error,
            Problems: problems);
    }
}
