using Fonti.Application.Campaigns;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Profiles;

namespace Fonti.Testing;

/// <summary>Campaign steps that find what the test says, and can hold a step until it is stopped, or fail it.</summary>
public sealed class FakeCampaignSteps : ICampaignStep
{
    private readonly List<CampaignStep> ran = [];

    /// <summary>Every step begun, in order, including one that was stopped or crashed.</summary>
    public IReadOnlyList<CampaignStep> Ran
    {
        get
        {
            lock (ran)
            {
                return [.. ran];
            }
        }
    }

    public Func<CampaignStep, StepOutcome> Outcome { get; set; } = _ => new StepOutcome(CandidatesFound: 1, ApprovedByRule: 1);

    /// <summary>Runs as each step begins, such as to move the clock.</summary>
    public Action<CampaignStep>? OnStep { get; set; }

    /// <summary>The step, counted from 0 over every step begun, that waits until it is stopped.</summary>
    public int? HoldAt { get; set; }

    /// <summary>The step, counted as for <see cref="HoldAt"/>, that throws as a power cut would end the process.</summary>
    public int? CrashAt { get; set; }

    /// <summary>Done when the held step has begun.</summary>
    public TaskCompletionSource Holding { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<StepOutcome> RunAsync(Profile profile, CampaignStep step, CancellationToken cancellationToken)
    {
        int index;
        lock (ran)
        {
            index = ran.Count;
            ran.Add(step);
        }

        OnStep?.Invoke(step);
        if (index == CrashAt)
        {
            throw new InvalidOperationException("The power went out.");
        }

        if (index == HoldAt)
        {
            Holding.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        return Outcome(step);
    }
}
