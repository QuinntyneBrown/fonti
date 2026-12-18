using System.CommandLine;
using System.Globalization;
using Fonti.Application.Campaigns;
using Fonti.Domain.Campaigns;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti campaign start, stop, resume and status (L2-044, L2-045).</summary>
internal static class CampaignCommand
{
    public static Command Build(CliContext context)
    {
        var profile = new Argument<string>("profile-id") { Description = "The profile's ID" };
        var duration = new Option<string>("--for") { Description = "How long the campaign runs, from 1h to 30d, such as 72h. The profile's own duration if left out" };
        var requests = new Option<int?>("--max-requests-per-day") { Description = "The most HTTP requests in a local day, up to 100000. The lower of the profile's and the settings' if left out" };
        var start = new Command("start", "Start a campaign for a profile and run it in this terminal") { profile, duration, requests };
        start.SetAction(async (result, cancellationToken) =>
        {
            Campaign campaign;
            await using (var scope = context.Scope())
            {
                campaign = await scope.ServiceProvider.GetRequiredService<StartCampaignHandler>()
                    .HandleAsync(new StartCampaign(result.GetRequiredValue(profile), result.GetValue(duration), result.GetValue(requests)), cancellationToken);
            }

            var json = result.GetValue(CommandTree.Json);
            if (!json)
            {
                context.Write(false, campaign, $"Started {campaign.Id} for {campaign.ProfileId}: {campaign.Plan.Count} steps, for {Duration(campaign.Duration)}. "
                    + $"It runs in this terminal. Stop it with Ctrl+C, or from another terminal with: fonti campaign stop {campaign.Id}");
            }

            return await RunAsync(context, campaign.Id, json, cancellationToken);
        });

        var id = new Argument<string>("campaign-id") { Description = "The campaign's ID" };
        var stop = new Command("stop", "Stop a campaign at its next checkpoint") { id };
        stop.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var (campaign, outcome) = await scope.ServiceProvider.GetRequiredService<StopCampaignHandler>().HandleAsync(result.GetRequiredValue(id), cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), new { id = campaign.Id, result = outcome.ToString() }, outcome switch
            {
                StopResult.Asked => $"{campaign.Id} stops at its next checkpoint, within 30 seconds, with its progress saved.",
                StopResult.Stopped => $"{campaign.Id} is stopped. Resume it with: fonti campaign resume {campaign.Id}",
                StopResult.AlreadyStopped => $"{campaign.Id} is already stopped.",
                _ => $"{campaign.Id} has already ended: {campaign.Ended}.",
            });
            return ExitCodes.Success;
        });

        var resumeId = new Argument<string>("campaign-id") { Description = "The campaign's ID" };
        var resume = new Command("resume", "Carry on with a stopped or interrupted campaign from its last checkpoint, in this terminal") { resumeId };
        resume.SetAction(async (result, cancellationToken) =>
        {
            Campaign campaign;
            await using (var scope = context.Scope())
            {
                campaign = await scope.ServiceProvider.GetRequiredService<ResumeCampaignHandler>().HandleAsync(result.GetRequiredValue(resumeId), cancellationToken);
            }

            var json = result.GetValue(CommandTree.Json);
            if (!json)
            {
                context.Write(false, campaign, $"Resumed {campaign.Id} at step {campaign.StepsDone + 1} of {campaign.Plan.Count}, with {Duration(campaign.TimeLeft)} left.");
            }

            return await RunAsync(context, campaign.Id, json, cancellationToken);
        });

        var statusId = new Argument<string?>("campaign-id") { Description = "The campaign's ID", Arity = ArgumentArity.ZeroOrOne };
        var status = new Command("status", "Show the progress of campaigns") { statusId };
        status.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
            var json = result.GetValue(CommandTree.Json);
            if (result.GetValue(statusId) is { } one)
            {
                var campaign = await scope.ServiceProvider.GetRequiredService<ICampaignStore>().FindAsync(one, cancellationToken)
                    ?? throw new CampaignNotFoundException();
                context.Write(json, View(campaign, now), Detail(campaign, now));
                return ExitCodes.Success;
            }

            var campaigns = await scope.ServiceProvider.GetRequiredService<ICampaignStore>().ListAsync(cancellationToken);
            context.Write(json, campaigns.Select(c => View(c, now)), campaigns.Count == 0
                ? "No campaign has run. Start one with: fonti campaign start <profile-id>"
                : TextTable.Format(
                    ["ID", "Profile", "State", "Steps", "Found", "Approved", "Waiting", "Time left"],
                    campaigns.Select(c => (new[]
                    {
                        c.Id, c.ProfileId, State(c, now), $"{c.StepsDone} of {c.Plan.Count}", Count(c.CandidatesFound), Count(c.ApprovedByRule),
                        Count(c.AwaitingReview), c.State == CampaignState.Finished ? "-" : Duration(c.TimeLeft),
                    }, (string?)null))));
            return ExitCodes.Success;
        });

        return new Command("campaign", "Run discovery and collection for a profile unattended") { start, stop, resume, status };
    }

    private static async Task<int> RunAsync(CliContext context, string id, bool json, CancellationToken cancellationToken)
    {
        await using var scope = context.Scope();
        var campaign = await scope.ServiceProvider.GetRequiredService<RunCampaignHandler>().RunAsync(
            id,
            json ? null : (at, step, outcome) => context.Write(false, at, Step(at, step, outcome)),
            cancellationToken,
            json ? null : waiting => context.Write(false, waiting, $"{Campaign.WaitingForBudget}: {Budget(waiting)}. It carries on at {Time(waiting.WaitingUntil!.Value)}."));
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        context.Write(json, View(campaign, now), campaign.State == CampaignState.Stopped
            ? $"{campaign.Id} stopped at a checkpoint after {campaign.StepsDone} of {campaign.Plan.Count} steps. Resume it with: fonti campaign resume {campaign.Id}"
            : $"{campaign.Id} ended: {campaign.Ended}. {Progress(campaign)} Its approved sources keep running on their schedules.");
        return ExitCodes.Success;
    }

    private static string Step(Campaign at, CampaignStep step, StepOutcome outcome)
    {
        var line = $"Step {at.StepsDone} of {at.Plan.Count}, {step.Municipality} · {step.Query}: " + (outcome.Failure is { } failure
            ? $"failed: {failure}"
            : $"found {outcome.CandidatesFound}, {outcome.ApprovedByRule} approved by rule, {outcome.AwaitingReview} awaiting review.");
        if (outcome.JobsRun > 0 || outcome.WorkingAdapters > 0)
        {
            line += $" {outcome.WorkingAdapters} working {(outcome.WorkingAdapters == 1 ? "adapter" : "adapters")}, {outcome.JobsRun} first {(outcome.JobsRun == 1 ? "job" : "jobs")}, {outcome.EventsWritten} events written.";
        }

        return string.Join(Environment.NewLine, (outcome.Problems ?? []).Select(p => "  Could not set up " + p).Prepend(line));
    }

    private static string Budget(Campaign c) =>
        $"{c.RequestsToday:N0} of {c.MaxRequestsPerDay:N0} requests and {c.TokensToday:N0} of {c.MaxTokensPerDay:N0} tokens used today";

    private static object View(Campaign c, DateTimeOffset now) => new
    {
        id = c.Id,
        profile = c.ProfileId,
        state = State(c, now),
        ended = c.Ended,
        startedAt = c.StartedAt,
        endedAt = c.EndedAt,
        durationHours = c.Duration.TotalHours,
        timeLeftMinutes = (int)c.TimeLeft.TotalMinutes,
        stepsDone = c.StepsDone,
        steps = c.Plan.Count,
        stepsFailed = c.StepsFailed,
        nextStep = c.NextStep is { } next ? new { municipality = next.Municipality, category = next.Category, query = next.Query } : null,
        candidatesFound = c.CandidatesFound,
        approvedByRule = c.ApprovedByRule,
        awaitingReview = c.AwaitingReview,
        workingAdapters = c.WorkingAdapters,
        jobsRun = c.JobsRun,
        eventsWritten = c.EventsWritten,
        sourcesFailed = c.SourcesFailed,
        waitingUntil = c.State == CampaignState.Running ? c.WaitingUntil : null,
        maxRequestsPerDay = c.MaxRequestsPerDay,
        maxTokensPerDay = c.MaxTokensPerDay,
        budgetDay = c.BudgetDay,
        requestsToday = c.RequestsToday,
        tokensToday = c.TokensToday,
    };

    private static string Detail(Campaign c, DateTimeOffset now)
    {
        (string Label, string? Value)[] details =
        [
            ("Profile", c.ProfileId),
            ("State", State(c, now) + c.State switch
            {
                CampaignState.Stopped => $". Resume it with: fonti campaign resume {c.Id}",
                CampaignState.Running when c.IsInterrupted(now) => $". Nothing is running it. Resume it with: fonti campaign resume {c.Id}",
                _ => string.Empty,
            }),
            ("Started", Time(c.StartedAt)),
            ("Ended", c.EndedAt is { } ended ? Time(ended) : null),
            ("Time left", c.State == CampaignState.Finished ? null : $"{Duration(c.TimeLeft)} of {Duration(c.Duration)}"),
            ("Steps", $"{c.StepsDone} of {c.Plan.Count} done" + (c.StepsFailed > 0 ? $", {c.StepsFailed} failed" : string.Empty)),
            ("Next step", c.NextStep is { } next && c.State != CampaignState.Finished ? $"{next.Municipality} · {next.Query}" : null),
            ("Candidates", $"{c.CandidatesFound} found, {c.ApprovedByRule} approved by rule, {c.AwaitingReview} awaiting review"),
            ("Working adapters", Count(c.WorkingAdapters)),
            ("Waiting until", c.State == CampaignState.Running && c.WaitingUntil is { } until ? Time(until) : null),
            ("Jobs", $"{c.JobsRun} run, {c.EventsWritten} events written"),
            ("Sources failed", c.SourcesFailed > 0 ? Count(c.SourcesFailed) : null),
            ("Budget", c.BudgetDay is { } day ? $"{Budget(c)} ({day})" : $"{c.MaxRequestsPerDay:N0} requests and {c.MaxTokensPerDay:N0} tokens a day"),
        ];
        return string.Join(Environment.NewLine, details.Where(d => d.Value is not null)
            .Select(d => $"{d.Label,-18}{d.Value}")
            .Prepend(string.Empty)
            .Prepend(c.Id));
    }

    private static string Progress(Campaign c) =>
        $"{c.StepsDone} of {c.Plan.Count} steps, {c.CandidatesFound} candidates found, {c.ApprovedByRule} approved by rule, {c.AwaitingReview} awaiting review.";

    private static string State(Campaign c, DateTimeOffset now) => c.State switch
    {
        CampaignState.Finished => $"Ended: {c.Ended}",
        CampaignState.Stopped => "Stopped",
        _ when c.IsInterrupted(now) => "Interrupted",
        _ when c.StopRequested => "Stopping",
        _ when c.WaitingUntil is not null => Campaign.WaitingForBudget,
        _ => "Running",
    };

    private static string Duration(TimeSpan time) => time switch
    {
        { TotalDays: >= 1 } when time.TotalHours % 24 == 0 => $"{time.TotalDays:0} {(time.TotalDays == 1 ? "day" : "days")}",
        { TotalHours: >= 1 } => $"{Math.Floor(time.TotalHours):0} {(Math.Floor(time.TotalHours) == 1 ? "hour" : "hours")}"
            + (time.Minutes > 0 ? $" {time.Minutes} min" : string.Empty),
        _ => $"{time.TotalMinutes:0} min",
    };

    private static string Count(int count) => count.ToString(CultureInfo.InvariantCulture);

    private static string Time(DateTimeOffset time) => time.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
