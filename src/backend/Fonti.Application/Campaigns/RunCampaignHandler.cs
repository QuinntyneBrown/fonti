using Fonti.Application.Profiles;
using Fonti.Domain.Campaigns;
using Microsoft.Extensions.Logging;

namespace Fonti.Application.Campaigns;

/// <summary>
/// Runs a campaign from its last checkpoint until its plan is finished, its time is up or the owner
/// stops it, saving a checkpoint after every step (L2-044, L2-045).
/// </summary>
public sealed partial class RunCampaignHandler(
    ICampaignStore campaigns, IProfileStore profiles, ICampaignStep steps, TimeProvider clock, ILogger<RunCampaignHandler> log)
{
    /// <summary>How often a running campaign checks in and looks for a stop. Well within the 30 seconds of L2-044.</summary>
    public static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(5);

    /// <param name="checkpoint">Told after each step, such as to print progress.</param>
    public async Task<Campaign> RunAsync(string id, Action<Campaign, CampaignStep, StepOutcome>? checkpoint, CancellationToken cancellationToken)
    {
        var campaign = await campaigns.FindAsync(id, cancellationToken) ?? throw new CampaignNotFoundException();
        var profile = await profiles.LoadAsync(campaign.ProfileId, cancellationToken);
        while (true)
        {
            if (campaign.State != CampaignState.Running)
            {
                return campaign;
            }

            var now = clock.GetUtcNow();
            if (campaign.StopRequested)
            {
                return await ChangeAsync(id, c => c.Stop(now));
            }

            if (campaign.NextStep is not { } step)
            {
                return await ChangeAsync(id, c => c.Finish(Campaign.PlanComplete, now));
            }

            if (campaign.TimeLeft == TimeSpan.Zero || TimeSpan.FromSeconds(campaign.RunningSeconds) + (now - campaign.CheckedInAt) >= campaign.Duration)
            {
                return await ChangeAsync(id, c => c.Finish(Campaign.TimeIsUp, now));
            }

            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var watching = WatchAsync(id, stop);
            StepOutcome outcome;
            try
            {
                outcome = await steps.RunAsync(profile, step, stop.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && stop.IsCancellationRequested)
            {
                // The owner asked it to stop. The step is not finished, so it runs again on resume.
                return await ChangeAsync(id, c => c.Stop(clock.GetUtcNow()));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Ctrl+C, or the service stopping: stop at this checkpoint, saved.
                await campaigns.ChangeAsync(id, c => c.Stop(clock.GetUtcNow()), CancellationToken.None);
                throw;
            }
            catch (SetupException)
            {
                // Every step would fail the same way, so the campaign stops here until the owner fixes it.
                await campaigns.ChangeAsync(id, c => c.Stop(clock.GetUtcNow()), CancellationToken.None);
                throw;
            }
            catch (FontiException failure)
            {
                StepFailed(id, step.Query, failure.Message);
                outcome = new StepOutcome(Failure: failure.Message);
            }
            finally
            {
                await stop.CancelAsync();
                await watching;
            }

            campaign = await ChangeAsync(id, c => c.Checkpoint(outcome, clock.GetUtcNow()));
            checkpoint?.Invoke(campaign, step, outcome);
        }

        Task<Campaign> ChangeAsync(string campaignId, Action<Campaign> change) =>
            campaigns.ChangeAsync(campaignId, change, CancellationToken.None)!;
    }

    /// <summary>Checks in every few seconds while a step runs, and ends the step when the owner asks the campaign to stop.</summary>
    private async Task WatchAsync(string id, CancellationTokenSource stop)
    {
        try
        {
            while (true)
            {
                await Task.Delay(CheckEvery, clock, stop.Token);
                var now = clock.GetUtcNow();
                if (await campaigns.ChangeAsync(id, c => c.CheckIn(now), stop.Token) is { StopRequested: true })
                {
                    await stop.CancelAsync();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The step ended.
        }
    }

    [LoggerMessage(LogLevel.Warning, "Campaign {Campaign} step {Query} failed: {Reason}")]
    private partial void StepFailed(string campaign, string query, string reason);
}
