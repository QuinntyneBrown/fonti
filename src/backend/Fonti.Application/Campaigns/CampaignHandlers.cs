using Fonti.Application.Profiles;
using Fonti.Application.Settings;
using Fonti.Application.Sources;
using Fonti.Domain.Campaigns;

namespace Fonti.Application.Campaigns;

/// <param name="For">Such as 72h or 3d; the profile's duration if null.</param>
/// <param name="MaxRequestsPerDay">Replaces the default of the profile and the settings, whichever is lower (L2-046).</param>
public sealed record StartCampaign(string ProfileId, string? For, int? MaxRequestsPerDay = null);

/// <summary>fonti campaign start: plans a campaign for a profile (L2-044, L2-045). <see cref="RunCampaignHandler"/> runs it.</summary>
public sealed class StartCampaignHandler(IProfileStore profiles, ICampaignStore campaigns, ISettingsStore settings, TimeProvider clock)
{
    public async Task<Campaign> HandleAsync(StartCampaign command, CancellationToken cancellationToken)
    {
        var profile = await profiles.LoadAsync(command.ProfileId, cancellationToken);
        var duration = command.For is { } text
            ? ScheduleSourceHandler.Interval(text) ?? throw new InvalidInputException("Give how long the campaign runs, such as 72h or 3d.")
            : TimeSpan.FromHours(profile.Campaign.DurationHours);
        if (duration < Campaign.Shortest || duration > Campaign.Longest)
        {
            throw new InvalidInputException("A campaign runs for at least 1 hour and at most 30 days.");
        }

        if ((await campaigns.ListAsync(cancellationToken)).FirstOrDefault(c => c.ProfileId == profile.Id && c.State == CampaignState.Running) is { } running)
        {
            throw new InvalidInputException($"A campaign for this profile is already running. It is {running.Id}.");
        }

        if (command.MaxRequestsPerDay is < 1 or > Campaign.MostRequestsPerDay)
        {
            throw new InvalidInputException("The most requests a day must be from 1 to 100,000.");
        }

        var saved = await settings.LoadAsync(cancellationToken);
        if (saved.Contact is null)
        {
            throw new ContactRequiredException();
        }

        var requests = command.MaxRequestsPerDay ?? Math.Min(profile.Campaign.MaxRequestsPerDay, saved.MaxRequestsPerDay);
        var tokens = Math.Min(profile.Campaign.MaxTokensPerDay, saved.MaxTokensPerDay);

        var plan = CampaignStep.PlanFor(profile);
        if (plan.Count == 0)
        {
            throw new InvalidInputException("The profile has no seed queries, so a campaign would have nothing to search.");
        }

        return await campaigns.AddAsync(new Campaign(profile.Id, plan, duration, clock.GetUtcNow(), requests, tokens), cancellationToken);
    }
}

public enum StopResult
{
    /// <summary>The process running it stops it at its next checkpoint.</summary>
    Asked,

    /// <summary>Nothing was running it, so it is stopped now.</summary>
    Stopped,

    AlreadyStopped,

    AlreadyFinished,
}

/// <summary>fonti campaign stop (L2-044).</summary>
public sealed class StopCampaignHandler(ICampaignStore campaigns, TimeProvider clock)
{
    public async Task<(Campaign Campaign, StopResult Result)> HandleAsync(string id, CancellationToken cancellationToken)
    {
        var result = StopResult.Asked;
        var campaign = await campaigns.ChangeAsync(id, c =>
        {
            var now = clock.GetUtcNow();
            result = c.State switch
            {
                CampaignState.Finished => StopResult.AlreadyFinished,
                CampaignState.Stopped => StopResult.AlreadyStopped,
                _ when c.IsInterrupted(now) => StopResult.Stopped,
                _ => StopResult.Asked,
            };
            if (result == StopResult.Stopped)
            {
                c.Stop(now);
            }
            else if (result == StopResult.Asked)
            {
                c.RequestStop();
            }
        }, cancellationToken) ?? throw new CampaignNotFoundException();
        return (campaign, result);
    }
}

/// <summary>fonti campaign resume: lets a stopped or interrupted campaign carry on from its last checkpoint (L2-044).</summary>
public sealed class ResumeCampaignHandler(ICampaignStore campaigns, TimeProvider clock)
{
    public async Task<Campaign> HandleAsync(string id, CancellationToken cancellationToken)
    {
        var found = await campaigns.FindAsync(id, cancellationToken) ?? throw new CampaignNotFoundException();
        var now = clock.GetUtcNow();
        if (found.State == CampaignState.Finished)
        {
            throw new InvalidInputException($"{found.Id} has ended: {found.Ended}. Start another with: fonti campaign start {found.ProfileId}");
        }

        if (found.State == CampaignState.Running && !found.IsInterrupted(now))
        {
            throw new InvalidInputException($"{found.Id} is already running.");
        }

        return (await campaigns.ChangeAsync(id, c => c.Resume(now), cancellationToken))!;
    }
}
