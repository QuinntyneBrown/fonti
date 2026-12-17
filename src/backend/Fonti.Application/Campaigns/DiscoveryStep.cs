using Fonti.Application.Discovery;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Profiles;
using Fonti.Domain.Sources;

namespace Fonti.Application.Campaigns;

/// <summary>A step searches for its query with the limits of L2-004, saving and checking what it finds (L2-047).</summary>
public sealed class DiscoveryStep(DiscoverSourcesHandler discovery) : ICampaignStep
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

        return new StepOutcome(
            CandidatesFound: report.Added.Count,
            ApprovedByRule: report.Added.Count(s => s.State == SourceState.Approved),
            AwaitingReview: report.Added.Count(s => s.State == SourceState.Proposed),
            Failure: report.Run.Error);
    }
}
