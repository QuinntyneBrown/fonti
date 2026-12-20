using Fonti.Application.Profiles;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Profiles;

namespace Fonti.Application.Campaigns;

/// <summary>Where a campaign is, as the Campaigns screens show it.</summary>
public enum CampaignStatus
{
    Running,

    /// <summary>The day's budget is spent; it waits for the next local day (L2-046).</summary>
    Waiting,

    /// <summary>The owner asked it to stop; it stops at its next checkpoint (L2-044).</summary>
    Stopping,

    Stopped,

    /// <summary>Its plan is done or its time is up: <see cref="CampaignLine.Ended"/> says which.</summary>
    Finished,
}

/// <param name="Number">Counts the campaigns, as "Campaign 3".</param>
/// <param name="EndsAt">When a running one ends if nothing pauses it.</param>
/// <param name="EndedAt">When it finished, or was stopped.</param>
/// <param name="RanMinutes">The time it has run, not counting stops.</param>
/// <param name="Problem">Why it stopped by itself, such as a missing key; null when the owner stopped it.</param>
/// <param name="Now">The step it is on, such as "Prenatal classes and workshops · Brampton".</param>
public sealed record CampaignLine(
    string Id, int Number, string ProfileId, string Name, CampaignStatus Status, string? Ended, string? Problem, DateTimeOffset StartedAt,
    DateTimeOffset? EndsAt, DateTimeOffset? EndedAt, int DurationHours, int RanMinutes, int StepsDone, int Steps, string? Now,
    int CandidatesFound, int ApprovedByRule, int AwaitingReview, int WorkingAdapters, int JobsRun, int EventsWritten);

/// <summary>A profile that a campaign can start for, with the size of its plan.</summary>
/// <param name="AutoApprove">Sources that pass every rule are approved without the owner.</param>
/// <param name="FirstMunicipalities">The first municipalities the campaign searches, in order.</param>
/// <param name="FewestQueries">The fewest queries a category has in a municipality.</param>
/// <param name="MostQueries">The most.</param>
public sealed record ProfileChoice(
    string Id, string Name, int DurationHours, int MaxRequestsPerDay, int Categories, int Municipalities, int FewestQueries, int MostQueries, int Steps,
    bool AutoApprove, IReadOnlyList<string> FirstMunicipalities);

/// <param name="Campaigns">Newest first.</param>
public sealed record CampaignList(IReadOnlyList<CampaignLine> Campaigns, IReadOnlyList<ProfileChoice> Profiles);

/// <summary>A category in a municipality: null when no step for it has run and none runs now.</summary>
/// <param name="Now">The campaign is searching it now.</param>
public sealed record CoverageCellView(int Sources, int Events, bool Now);

/// <param name="Id">The category's ID.</param>
/// <param name="Category">Its name.</param>
public sealed record CoverageRowView(string Id, string Category, IReadOnlyList<CoverageCellView?> Cells);

/// <param name="Query">Its search, such as "prenatal classes Brampton".</param>
/// <param name="Number">Which of the cell's queries it is, from 1.</param>
/// <param name="Of">How many queries the cell has.</param>
public sealed record StepView(string Category, string Municipality, string Query, int Number, int Of);

/// <summary>Everything the campaign page shows (L2-056, L2-045, L2-046).</summary>
/// <param name="Municipalities">The grid's columns, in the order they are searched.</param>
public sealed record CampaignDetails(
    CampaignLine Line, IReadOnlyList<string> Municipalities, IReadOnlyList<CoverageRowView> Coverage, StepView? Step,
    int RequestsToday, int MaxRequestsPerDay, long TokensToday, long MaxTokensPerDay, DateTimeOffset? WaitingUntil);

/// <summary>Reads the Campaigns screen and a campaign's page from the catalog and the profiles.</summary>
public sealed class CampaignViews(ICampaignStore campaigns, IProfileStore profiles, TimeProvider clock)
{
    public async Task<CampaignList> ListAsync(CancellationToken cancellationToken)
    {
        var all = await campaigns.ListAsync(cancellationToken);
        var known = new Dictionary<string, Profile?>();
        List<CampaignLine> lines = [];
        foreach (var campaign in all.OrderByDescending(c => c.Number))
        {
            lines.Add(Line(campaign, await ProfileAsync(campaign.ProfileId, known, cancellationToken)));
        }

        // A file with problems cannot start a campaign; the Profiles screen shows why.
        var readable = (await profiles.ReadAllAsync(cancellationToken)).Select(f => f.Profile).OfType<Profile>();
        var choices = readable.Select(p =>
        {
            var plan = CampaignStep.PlanFor(p);
            var cells = plan.GroupBy(s => (s.Municipality, s.Category)).Select(g => g.Count()).DefaultIfEmpty(0).ToList();
            return new ProfileChoice(
                p.Id, p.Name, p.Campaign.DurationHours, p.Campaign.MaxRequestsPerDay, p.Categories.Count, p.Area.Municipalities.Count,
                cells.Min(), cells.Max(), plan.Count, p.AutoApprove, [.. p.Area.Municipalities.Take(2)]);
        });
        return new CampaignList(lines, [.. choices]);
    }

    /// <exception cref="CampaignNotFoundException">No campaign has that ID.</exception>
    public async Task<CampaignDetails> FindAsync(string id, CancellationToken cancellationToken)
    {
        var campaign = await campaigns.FindAsync(id, cancellationToken) ?? throw new CampaignNotFoundException();
        var profile = await ProfileAsync(campaign.ProfileId, [], cancellationToken);
        var line = Line(campaign, profile);
        var active = line.Status is CampaignStatus.Running or CampaignStatus.Waiting or CampaignStatus.Stopping;
        var step = active ? campaign.NextStep : null;

        // The profile's order, then any municipality or category a changed profile no longer has.
        var municipalities = (profile?.Area.Municipalities ?? []).Concat(campaign.Plan.Select(s => s.Municipality)).Distinct().ToList();
        var categories = (profile?.Categories.Select(c => c.Id) ?? []).Concat(campaign.Plan.Select(s => s.Category)).Distinct().ToList();
        var rows = categories.Select(category => new CoverageRowView(
            category,
            CategoryName(profile, category),
            [.. municipalities.Select(municipality =>
            {
                var now = step is not null && step.Municipality == municipality && step.Category == category;
                var found = campaign.Coverage.FirstOrDefault(c => c.Municipality == municipality && c.Category == category);
                return found is null && !now ? null : new CoverageCellView(found?.Sources ?? 0, found?.Events ?? 0, now);
            })])).ToList();

        StepView? stepView = null;
        if (step is not null)
        {
            var cell = campaign.Plan.Where(s => s.Municipality == step.Municipality && s.Category == step.Category).ToList();
            stepView = new StepView(CategoryName(profile, step.Category), step.Municipality, step.Query, cell.IndexOf(step) + 1, cell.Count);
        }

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), clock.LocalTimeZone).DateTime);
        return new CampaignDetails(
            line, municipalities, rows, stepView,
            campaign.MaxRequestsPerDay - campaign.RequestsLeft(today), campaign.MaxRequestsPerDay,
            campaign.MaxTokensPerDay - campaign.TokensLeft(today), campaign.MaxTokensPerDay,
            campaign.WaitingUntil);
    }

    private async Task<Profile?> ProfileAsync(string id, Dictionary<string, Profile?> known, CancellationToken cancellationToken)
    {
        if (known.TryGetValue(id, out var profile))
        {
            return profile;
        }

        try
        {
            profile = await profiles.LoadAsync(id, cancellationToken);
        }
        catch (FontiException)
        {
            // The profile was removed or broken: the campaign still shows, by the profile's ID.
            profile = null;
        }

        known[id] = profile;
        return profile;
    }

    private static string CategoryName(Profile? profile, string id) => profile?.Categories.FirstOrDefault(c => c.Id == id)?.Name ?? id;

    private CampaignLine Line(Campaign campaign, Profile? profile)
    {
        var now = clock.GetUtcNow();
        var status = campaign.State switch
        {
            CampaignState.Finished => CampaignStatus.Finished,
            CampaignState.Stopped => CampaignStatus.Stopped,
            _ when campaign.StopRequested => CampaignStatus.Stopping,
            _ when campaign.WaitingUntil is not null => CampaignStatus.Waiting,
            _ => CampaignStatus.Running,
        };
        var step = campaign.NextStep;
        var running = status is CampaignStatus.Running or CampaignStatus.Waiting or CampaignStatus.Stopping;
        return new CampaignLine(
            campaign.Id, campaign.Number, campaign.ProfileId, profile?.Name ?? campaign.ProfileId, status, campaign.Ended,
            status == CampaignStatus.Stopped ? campaign.Problem : null, campaign.StartedAt,
            running ? now + campaign.TimeLeft : null,
            campaign.State == CampaignState.Finished ? campaign.EndedAt : campaign.State == CampaignState.Stopped ? campaign.CheckedInAt : null,
            (int)campaign.Duration.TotalHours, (int)(campaign.RunningSeconds / 60), campaign.StepsDone, campaign.Plan.Count,
            running && step is not null ? $"{CategoryName(profile, step.Category)} · {step.Municipality}" : null,
            campaign.CandidatesFound, campaign.ApprovedByRule, campaign.AwaitingReview, campaign.WorkingAdapters, campaign.JobsRun,
            campaign.EventsWritten);
    }
}
