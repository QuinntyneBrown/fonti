using Fonti.Application.Secrets;
using Fonti.Domain.Runs;
using Microsoft.Extensions.Logging;

namespace Fonti.Application.Runs;

/// <summary>What a run is about: a job has a source, and every run has a topic if it is known.</summary>
public sealed record RunSubject(RunKind Kind, string? SourceId, string? Topic);

/// <summary>What a run that worked produced.</summary>
public sealed record RunOutcome(
    int Count, string? OutputPath = null, bool Truncated = false, IReadOnlyDictionary<string, int>? LeftOut = null, IReadOnlyList<string>? Notes = null);

/// <summary>Does a piece of work and leaves its run record, however the work ends (L2-036).</summary>
public sealed partial class RunRecorder(IRunStore store, SecretMasker masker, TimeProvider clock, ILogger<RunRecorder> log)
{
    /// <summary>
    /// Returns the finished record. A failure is in the record, not thrown, so that a batch can go
    /// on; only stopping is thrown on.
    /// </summary>
    public async Task<Run> RecordAsync(
        RunSubject subject, Func<RunScope, CancellationToken, Task<RunOutcome>> work, CancellationToken cancellationToken)
    {
        var run = new Run(subject.Kind, subject.SourceId, subject.Topic, clock.GetUtcNow());
        await store.AddAsync(run, cancellationToken);
        var scope = RunScope.Begin();
        using var logScope = log.BeginScope(new Dictionary<string, object> { ["RunId"] = run.Id });
        Started(run.Kind, subject.SourceId ?? subject.Topic);
        try
        {
            var outcome = await work(scope, cancellationToken);
            run.Succeed(
                outcome.Count, outcome.OutputPath, scope.Requests, clock.GetUtcNow(), outcome.Truncated, outcome.LeftOut,
                outcome.Notes?.Select(masker.Mask).ToList());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            run.Cancel(scope.Requests, clock.GetUtcNow());
            throw;
        }
        catch (Exception failure)
        {
            run.Fail(masker.Mask(failure.Message), scope.Requests, clock.GetUtcNow(), failure is SetupException);
            Failed(failure);
        }
        finally
        {
            // Saved even when the work was stopped.
            await store.UpdateAsync(run, CancellationToken.None);
            Ended(run.Result, run.Count, run.Requests);
        }

        return run;
    }

    [LoggerMessage(LogLevel.Information, "{Kind} started for {Subject}")]
    private partial void Started(RunKind kind, string? subject);

    [LoggerMessage(LogLevel.Error, "The run failed")]
    private partial void Failed(Exception failure);

    [LoggerMessage(LogLevel.Information, "The run ended: {Result}, {Count} items, {Requests} requests")]
    private partial void Ended(RunResult result, int count, int requests);
}
