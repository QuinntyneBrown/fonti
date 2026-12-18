using Fonti.Domain.Profiles;

namespace Fonti.Domain.Campaigns;

public enum CampaignState
{
    Running,
    Stopped,
    Finished,
}

/// <summary>One search of a campaign's plan: a seed query for one category in one municipality (L2-045).</summary>
/// <param name="Category">The category's ID.</param>
public sealed record CampaignStep(string Municipality, string Category, string Organisation, string Query)
{
    /// <summary>The steps for a profile: each municipality in the profile's order, and in it each category's seed queries in order (L2-045).</summary>
    public static IReadOnlyList<CampaignStep> PlanFor(Profile profile) =>
        [.. profile.PlanSearches().Select(s => new CampaignStep(s.Municipality, s.Category.Id, s.Organisation, s.Query))];
}

/// <summary>What the steps of one category in one municipality found, for the coverage grid (L2-056).</summary>
/// <param name="Sources">Candidates the steps found.</param>
public sealed record CoverageCount(string Municipality, string Category, int Sources, int Events);

/// <summary>What one step found and did, added to the campaign's progress at its checkpoint.</summary>
/// <param name="Problems">A source of the step that could not be set up or run, with why; the campaign carries on (L2-047).</param>
public sealed record StepOutcome(
    int CandidatesFound = 0, int ApprovedByRule = 0, int AwaitingReview = 0, int WorkingAdapters = 0, int JobsRun = 0, int EventsWritten = 0,
    string? Failure = null, IReadOnlyList<string>? Problems = null);

/// <summary>
/// Discovery and collection for one profile, unattended, for a set time (L2-044, L2-045). Its progress is
/// saved at a checkpoint after every step, so that it carries on from there after a stop or a crash.
/// </summary>
public sealed class Campaign
{
    public const string PlanComplete = "Plan complete";
    public const string TimeIsUp = "Time is up";
    public const string WaitingForBudget = "Waiting for tomorrow's budget";

    /// <summary>The most requests a campaign may make in a local day when the owner raises it (L2-046).</summary>
    public const int MostRequestsPerDay = 100_000;

    public static readonly TimeSpan Shortest = TimeSpan.FromHours(1);
    public static readonly TimeSpan Longest = TimeSpan.FromDays(30);

    /// <summary>A running campaign that has not checked in for this long was ended by a crash or a restart.</summary>
    public static readonly TimeSpan SilentAfter = TimeSpan.FromMinutes(2);

    public Campaign(string profileId, IReadOnlyList<CampaignStep> plan, TimeSpan duration, DateTimeOffset startedAt, int maxRequestsPerDay, long maxTokensPerDay)
    {
        if (maxRequestsPerDay is < 1 or > MostRequestsPerDay || maxTokensPerDay < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRequestsPerDay), "A campaign makes from 1 to 100,000 requests a day, and uses at least 1 token.");
        }

        MaxRequestsPerDay = maxRequestsPerDay;
        MaxTokensPerDay = maxTokensPerDay;
        if (duration < Shortest || duration > Longest)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "A campaign runs from 1 hour to 30 days.");
        }

        ProfileId = profileId;
        Plan = plan;
        DurationMinutes = (int)duration.TotalMinutes;
        StartedAt = startedAt;
        CheckedInAt = startedAt;
    }

    private Campaign()
    {
        ProfileId = string.Empty;
        Plan = [];
    }

    /// <summary>Counted up by the catalog.</summary>
    public int Number { get; private set; }

    public string Id => $"cmp_{Number:0000}";

    public string ProfileId { get; private set; }

    public IReadOnlyList<CampaignStep> Plan { get; private set; }

    /// <summary>How long it runs, counting only the time it is running.</summary>
    public int DurationMinutes { get; private set; }

    public TimeSpan Duration => TimeSpan.FromMinutes(DurationMinutes);

    /// <summary>The time it has been running, up to its last check-in.</summary>
    public long RunningSeconds { get; private set; }

    public TimeSpan TimeLeft => Duration - TimeSpan.FromSeconds(RunningSeconds) is var left && left > TimeSpan.Zero ? left : TimeSpan.Zero;

    public DateTimeOffset StartedAt { get; private set; }

    public CampaignState State { get; private set; } = CampaignState.Running;

    /// <summary>Why it finished: <see cref="PlanComplete"/> or <see cref="TimeIsUp"/>.</summary>
    public string? Ended { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    /// <summary>The owner asked it to stop; it stops at its next checkpoint (L2-044).</summary>
    public bool StopRequested { get; private set; }

    /// <summary>When the process running it last checked in.</summary>
    public DateTimeOffset CheckedInAt { get; private set; }

    /// <summary>The checkpoint: the steps finished, which are never repeated.</summary>
    public int StepsDone { get; private set; }

    public int StepsFailed { get; private set; }

    public int CandidatesFound { get; private set; }

    public int ApprovedByRule { get; private set; }

    public int AwaitingReview { get; private set; }

    public int WorkingAdapters { get; private set; }

    public int JobsRun { get; private set; }

    public int EventsWritten { get; private set; }

    public int SourcesFailed { get; private set; }

    /// <summary>Why it stopped by itself, so that it can say so; null when the owner stopped it or it runs.</summary>
    public string? Problem { get; private set; }

    /// <summary>What the finished steps found, by category and municipality, in the order first searched.</summary>
    public IReadOnlyList<CoverageCount> Coverage { get; private set; } = [];

    public int MaxRequestsPerDay { get; private set; }

    public long MaxTokensPerDay { get; private set; }

    /// <summary>The local day that <see cref="RequestsToday"/> and <see cref="TokensToday"/> count, as yyyy-MM-dd.</summary>
    public string? BudgetDay { get; private set; }

    public int RequestsToday { get; private set; }

    public long TokensToday { get; private set; }

    /// <summary>The day's budget is spent; it waits until then, the next local midnight (L2-046).</summary>
    public DateTimeOffset? WaitingUntil { get; private set; }

    public int RequestsLeft(DateOnly day) => BudgetDay == Day(day) ? Math.Max(0, MaxRequestsPerDay - RequestsToday) : MaxRequestsPerDay;

    public long TokensLeft(DateOnly day) => BudgetDay == Day(day) ? Math.Max(0, MaxTokensPerDay - TokensToday) : MaxTokensPerDay;

    /// <summary>Adds what a step used on a local day to that day's count.</summary>
    public void Used(DateOnly day, int requests, long tokens)
    {
        if (BudgetDay != Day(day))
        {
            BudgetDay = Day(day);
            RequestsToday = 0;
            TokensToday = 0;
        }

        RequestsToday += requests;
        TokensToday += tokens;
    }

    public void WaitUntil(DateTimeOffset until) => WaitingUntil = until;

    public void StopWaiting() => WaitingUntil = null;

    public CampaignStep? NextStep => StepsDone < Plan.Count ? Plan[StepsDone] : null;

    /// <summary>Running in the catalog, but nothing has run it for a while: a crash or restart ended its process.</summary>
    public bool IsInterrupted(DateTimeOffset now) => State == CampaignState.Running && now - CheckedInAt > SilentAfter;

    /// <summary>The process running it is still alive; counts the time since it last checked in.</summary>
    public void CheckIn(DateTimeOffset at)
    {
        if (State == CampaignState.Running && at > CheckedInAt)
        {
            RunningSeconds += (long)(at - CheckedInAt).TotalSeconds;
        }

        CheckedInAt = at;
    }

    /// <summary>Saves a finished step and what it did (L2-044).</summary>
    public void Checkpoint(StepOutcome outcome, DateTimeOffset at)
    {
        if (NextStep is { } step)
        {
            var found = Coverage.FirstOrDefault(c => c.Municipality == step.Municipality && c.Category == step.Category);
            Coverage = found is null
                ? [.. Coverage, new CoverageCount(step.Municipality, step.Category, outcome.CandidatesFound, outcome.EventsWritten)]
                : [.. Coverage.Select(c => c == found ? c with { Sources = c.Sources + outcome.CandidatesFound, Events = c.Events + outcome.EventsWritten } : c)];
        }

        CheckIn(at);
        StepsDone++;
        StepsFailed += outcome.Failure is null ? 0 : 1;
        CandidatesFound += outcome.CandidatesFound;
        ApprovedByRule += outcome.ApprovedByRule;
        AwaitingReview += outcome.AwaitingReview;
        WorkingAdapters += outcome.WorkingAdapters;
        JobsRun += outcome.JobsRun;
        EventsWritten += outcome.EventsWritten;
        SourcesFailed += outcome.Problems?.Count ?? 0;
    }

    private static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public void RequestStop() => StopRequested = State == CampaignState.Running;

    /// <param name="problem">Why it stopped by itself, such as a missing key; null when the owner stopped it.</param>
    public void Stop(DateTimeOffset at, string? problem = null)
    {
        Problem = problem;
        WaitingUntil = null;
        if (!IsInterrupted(at))
        {
            CheckIn(at);
        }

        State = CampaignState.Stopped;
        StopRequested = false;
    }

    /// <summary>Carries on from the last checkpoint; the time it was stopped does not count.</summary>
    public void Resume(DateTimeOffset at)
    {
        Problem = null;
        State = CampaignState.Running;
        StopRequested = false;
        CheckedInAt = at;
    }

    public void Finish(string reason, DateTimeOffset at)
    {
        CheckIn(at);
        State = CampaignState.Finished;
        StopRequested = false;
        WaitingUntil = null;
        Ended = reason;
        EndedAt = at;
    }
}
