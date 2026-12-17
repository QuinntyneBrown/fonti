using Fonti.Domain.Campaigns;
using Fonti.Domain.Profiles;

namespace Fonti.Application.Campaigns;

/// <summary>Keeps campaigns and their checkpoints in the catalog.</summary>
public interface ICampaignStore
{
    Task<Campaign> AddAsync(Campaign campaign, CancellationToken cancellationToken);

    Task<Campaign?> FindAsync(string id, CancellationToken cancellationToken);

    /// <summary>Reads the campaign, changes it and saves it, or returns null if there is none.</summary>
    Task<Campaign?> ChangeAsync(string id, Action<Campaign> change, CancellationToken cancellationToken);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<Campaign>> ListAsync(CancellationToken cancellationToken);
}

/// <summary>Runs one step of a campaign's plan, within the limits of L2-004.</summary>
public interface ICampaignStep
{
    Task<StepOutcome> RunAsync(Profile profile, CampaignStep step, CancellationToken cancellationToken);
}

public sealed class CampaignNotFoundException() : InvalidInputException("No campaign with that ID. List them with: fonti campaign status");
