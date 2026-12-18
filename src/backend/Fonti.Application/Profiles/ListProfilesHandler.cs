using Fonti.Application.Campaigns;
using Fonti.Domain.Campaigns;
using Fonti.Application.Sources;
using Fonti.Domain.Profiles;

namespace Fonti.Application.Profiles;

/// <param name="LastCampaign">Its newest campaign, if it has had one.</param>
public sealed record ProfileSummary(Profile Profile, int Sources, Campaign? LastCampaign);

/// <summary>Lists every profile with its number of sources and its last campaign (L2-038).</summary>
public sealed class ListProfilesHandler(IProfileStore profiles, ISourceStore sources, ICampaignStore campaigns)
{
    public async Task<IReadOnlyList<ProfileSummary>> HandleAsync(CancellationToken cancellationToken)
    {
        var all = await profiles.ListAsync(cancellationToken);
        var topics = await sources.ListTopicsAsync(cancellationToken);
        var started = await campaigns.ListAsync(cancellationToken);
        return [.. all.Select(p => new ProfileSummary(
            p,
            topics.FirstOrDefault(t => t.Topic.Slug == p.Id)?.Total ?? 0,
            started.Where(c => c.ProfileId == p.Id).MaxBy(c => c.Number)))];
    }
}
