using Fonti.Application.Adapters;
using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain.Profiles;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Campaigns;

/// <summary>What setting up an approved source did.</summary>
/// <param name="Problem">Why it stopped short, if it did.</param>
public sealed record Onboarded(Source Source, bool WorkingAdapter, bool JobRan, int Events, bool Scheduled, string? Problem);

/// <summary>
/// Takes a source approved during a campaign from approval to collection without the owner: a built-in
/// adapter, or a generated one, a fixture and a test, the first job and its file, then a run once a
/// day (L2-047).
/// </summary>
public sealed class OnboardSourceHandler(
    ISourceStore sources, IAdapters adapters, RecordFixtureHandler record, TestAdapterHandler test, GenerateAdapterHandler generate,
    RunJobHandler jobs, TimeProvider clock)
{
    public async Task<Onboarded> HandleAsync(string sourceId, Profile profile, CancellationToken cancellationToken)
    {
        var source = await sources.FindAsync(sourceId, cancellationToken) ?? throw new SourceNotFoundException();
        string? problem;
        try
        {
            problem = await AdapterAsync(source, cancellationToken);
        }
        catch (FontiException failure) when (failure is not (SetupException or BudgetSpentException))
        {
            problem = failure.Message;
        }

        if (problem is not null)
        {
            return await FailedAsync(new Onboarded(source, false, false, 0, false, problem), cancellationToken);
        }

        JobReport job;
        try
        {
            job = await jobs.HandleAsync(new RunJob(source.Id), cancellationToken);
        }
        catch (FontiException failure) when (failure is not (SetupException or BudgetSpentException))
        {
            return await FailedAsync(new Onboarded(source, true, false, 0, false, $"its first job could not run: {failure.Message}"), cancellationToken);
        }

        if (job.Run.Result is not (RunResult.Succeeded or RunResult.NothingNew))
        {
            return await FailedAsync(new Onboarded(job.Source, true, true, 0, false, $"its first job failed: {job.Run.Error}"), cancellationToken);
        }

        var every = TimeSpan.FromHours(profile.Campaign.SourceIntervalHours);
        var scheduled = await sources.ChangeAsync(source.Id, s => s.Schedule(every), cancellationToken) ?? job.Source;
        return new Onboarded(scheduled, true, true, job.Run.Count, true, null);
    }

    /// <summary>
    /// Marks the source as needing attention, so that later steps that find it again do not try once
    /// more. A step that the day's budget cut short is tried again tomorrow instead (L2-046).
    /// </summary>
    private async Task<Onboarded> FailedAsync(Onboarded onboarded, CancellationToken cancellationToken)
    {
        if (UsageMeter.Current?.Spent == true)
        {
            throw new BudgetSpentException();
        }

        var marked = await sources.ChangeAsync(onboarded.Source.Id, s => s.CouldNotSetUp(onboarded.Problem!, clock.GetUtcNow()), cancellationToken);
        return onboarded with { Source = marked ?? onboarded.Source, Problem = $"{onboarded.Source.Id}: {onboarded.Problem}" };
    }

    /// <summary>Gives the source a tested adapter: the built-in one for its type if it can read the source, or else a generated one (L2-013, L2-014).</summary>
    /// <returns>Why it has none, or null.</returns>
    private async Task<string?> AdapterAsync(Source source, CancellationToken cancellationToken)
    {
        if (adapters.For(source) is { } builtIn && builtIn.Id != Source.GeneratedAdapter)
        {
            try
            {
                await record.HandleAsync(source.Id, cancellationToken);
                var tested = await test.HandleAsync(source.Id, cancellationToken);
                if (tested.Passed)
                {
                    return null;
                }
            }
            catch (AdapterException)
            {
                // The built-in adapter cannot read it, so the agent writes one.
            }
        }

        var generated = await generate.HandleAsync(source.Id, cancellationToken);
        return generated.Registered ? null : $"no adapter passed its test: {generated.Problems.FirstOrDefault()}";
    }
}
