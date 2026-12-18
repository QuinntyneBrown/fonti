using Fonti.Application.Profiles;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Profiles;
using Microsoft.Extensions.Logging;

namespace Fonti.Application.Campaigns;

/// <summary>
/// Runs a campaign from its last checkpoint until its plan is finished, its time is up or the owner
/// stops it, saving a checkpoint after every step (L2-044, L2-045). Each step counts against the day's
/// requests and tokens; when they run out, it waits for the next local day (L2-046).
/// </summary>
public sealed partial class RunCampaignHandler(
    ICampaignStore campaigns, IProfileStore profiles, ICampaignStep steps, TimeProvider clock, ILogger<RunCampaignHandler> log)
{
    /// <summary>How often a running campaign checks in and looks for a stop. Well within the 30 seconds of L2-044.</summary>
    public static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(5);

    /// <param name="checkpoint">Told after each step, such as to print progress.</param>
    /// <param name="waiting">Told when the day's budget is spent and the campaign waits for the next day.</param>
    /// <param name="pauseWhenCancelled">
    /// fonti serve stopping pauses the campaign at its checkpoint rather than stopping it, so that the
    /// next fonti serve carries on with it (L2-044, L2-051). Ctrl+C in a terminal stops it.
    /// </param>
    public async Task<Campaign> RunAsync(
        string id, Action<Campaign, CampaignStep, StepOutcome>? checkpoint, CancellationToken cancellationToken,
        Action<Campaign>? waiting = null, bool pauseWhenCancelled = false)
    {
        void Cancelled(Campaign c, DateTimeOffset now)
        {
            if (pauseWhenCancelled)
            {
                c.CheckIn(now);
            }
            else
            {
                c.Stop(now);
            }
        }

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

            if (TimeLeft(campaign, now) <= TimeSpan.Zero)
            {
                return await ChangeAsync(id, c => c.Finish(Campaign.TimeIsUp, now));
            }

            if (campaign.WaitingUntil is { } until)
            {
                campaign = await WaitAsync(campaign, until < now + TimeLeft(campaign, now) ? until : now + TimeLeft(campaign, now), Cancelled, cancellationToken);
                continue;
            }

            var day = Today(now);
            var meter = new UsageMeter(campaign.RequestsLeft(day), campaign.TokensLeft(day));
            if (campaign.RequestsLeft(day) == 0 || campaign.TokensLeft(day) == 0)
            {
                campaign = await ChangeAsync(id, c => c.WaitUntil(NextMidnight(now)));
                waiting?.Invoke(campaign);
                continue;
            }

            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var watching = WatchAsync(id, stop);
            StepOutcome outcome;
            try
            {
                outcome = await MeteredAsync(meter, profile, step, stop.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && stop.IsCancellationRequested)
            {
                // The owner asked it to stop. The step is not finished, so it runs again on resume.
                return await ChangeAsync(id, c => Spent(c, day, meter).Stop(clock.GetUtcNow()));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Ctrl+C, or the service stopping: stop or pause at this checkpoint, saved.
                await campaigns.ChangeAsync(id, c => Cancelled(Spent(c, day, meter), clock.GetUtcNow()), CancellationToken.None);
                throw;
            }
            catch (SetupException problem)
            {
                // Every step would fail the same way, so the campaign stops here until the owner fixes it.
                await campaigns.ChangeAsync(id, c => Spent(c, day, meter).Stop(clock.GetUtcNow(), problem.Message), CancellationToken.None);
                throw;
            }
            catch (FontiException failure)
            {
                outcome = new StepOutcome(Failure: failure.Message);
            }
            finally
            {
                await stop.CancelAsync();
                await watching;
            }

            if (meter.Spent)
            {
                // The step was cut short, so it is not finished: it runs again when the budget is back.
                var at = clock.GetUtcNow();
                campaign = await ChangeAsync(id, c =>
                {
                    Spent(c, day, meter).CheckIn(at);
                    c.WaitUntil(NextMidnight(at));
                });
                waiting?.Invoke(campaign);
                continue;
            }

            if (outcome.Failure is { } reason)
            {
                StepFailed(id, step.Query, reason);
            }

            foreach (var problem in outcome.Problems ?? [])
            {
                SourceFailed(id, problem);
            }

            campaign = await ChangeAsync(id, c => Spent(c, day, meter).Checkpoint(outcome, clock.GetUtcNow()));
            checkpoint?.Invoke(campaign, step, outcome);
        }

        Task<Campaign> ChangeAsync(string campaignId, Action<Campaign> change) =>
            campaigns.ChangeAsync(campaignId, change, CancellationToken.None)!;
    }

    /// <summary>The time it may still run: what is left at its last check-in, less the time since.</summary>
    private static TimeSpan TimeLeft(Campaign campaign, DateTimeOffset now) =>
        campaign.Duration - TimeSpan.FromSeconds(campaign.RunningSeconds) - (now > campaign.CheckedInAt ? now - campaign.CheckedInAt : TimeSpan.Zero);

    private static Campaign Spent(Campaign campaign, DateOnly day, UsageMeter meter)
    {
        campaign.Used(day, meter.Requests, meter.Tokens);
        return campaign;
    }

    private static async Task<StepOutcome> MeteredAsync(ICampaignStep steps, UsageMeter meter, Profile profile, CampaignStep step, CancellationToken cancellationToken)
    {
        UsageMeter.Use(meter);
        return await steps.RunAsync(profile, step, cancellationToken);
    }

    private Task<StepOutcome> MeteredAsync(UsageMeter meter, Profile profile, CampaignStep step, CancellationToken cancellationToken) =>
        MeteredAsync(steps, meter, profile, step, cancellationToken);

    /// <summary>Waits until the time given, checking in and looking for a stop as a step does.</summary>
    private async Task<Campaign> WaitAsync(Campaign campaign, DateTimeOffset until, Action<Campaign, DateTimeOffset> cancelled, CancellationToken cancellationToken)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var watching = WatchAsync(campaign.Id, stop);
        try
        {
            if (until > clock.GetUtcNow())
            {
                await Task.Delay(until - clock.GetUtcNow(), clock, stop.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The owner asked it to stop; the loop stops it.
            return (await campaigns.FindAsync(campaign.Id, CancellationToken.None))!;
        }
        catch (OperationCanceledException)
        {
            await campaigns.ChangeAsync(campaign.Id, c => cancelled(c, clock.GetUtcNow()), CancellationToken.None);
            throw;
        }
        finally
        {
            await stop.CancelAsync();
            await watching;
        }

        var now = clock.GetUtcNow();
        return (await campaigns.ChangeAsync(campaign.Id, c =>
        {
            c.CheckIn(now);
            c.StopWaiting();
        }, CancellationToken.None))!;
    }

    private DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, clock.LocalTimeZone).DateTime);

    /// <summary>The start of the next local day, when the day's budget is back (L2-046).</summary>
    private DateTimeOffset NextMidnight(DateTimeOffset now)
    {
        var zone = clock.LocalTimeZone;
        var tomorrow = TimeZoneInfo.ConvertTime(now, zone).Date.AddDays(1);
        return new DateTimeOffset(tomorrow, zone.GetUtcOffset(tomorrow));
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

    [LoggerMessage(LogLevel.Warning, "Campaign {Campaign}: {Problem}")]
    private partial void SourceFailed(string campaign, string problem);
}
