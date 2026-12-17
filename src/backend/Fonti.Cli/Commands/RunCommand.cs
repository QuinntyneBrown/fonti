using System.CommandLine;
using Fonti.Application;
using Fonti.Application.Runs;
using Fonti.Domain.Events;
using Fonti.Domain.Runs;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti run: runs a source's adapter and writes its events (L2-015), or runs a topic or every due source as a batch (L2-016, L2-018).</summary>
internal static class RunCommand
{
    public static Command Build(CliContext context)
    {
        var id = new Argument<string?>("source-id") { Description = "The source to run", Arity = ArgumentArity.ZeroOrOne };
        var limit = new Option<int?>("--limit") { Description = "Stop after this many events, and mark the run truncated" };
        var dryRun = new Option<bool>("--dry-run") { Description = "Fetch and read as usual, show the first events, but write no file" };
        var topic = new Option<string>("--topic") { Description = "Run every approved source in this topic, as one batch" };
        var due = new Option<bool>("--due") { Description = "Run every approved source whose interval has passed, as one batch" };
        var full = new Option<bool>("--full") { Description = "Read and write every event, not only what changed since the last run" };
        var command = new Command("run", "Run a source, a topic or every source that is due")
        {
            id,
            limit,
            dryRun,
            full,
            topic,
            due,
        };
        command.SetAction(async (result, cancellationToken) =>
        {
            var batchTopic = result.GetValue(topic);
            var batchDue = result.GetValue(due);
            if (new[] { result.GetValue(id) is not null, batchTopic is not null, batchDue }.Count(given => given) != 1)
            {
                throw new InvalidInputException("Give one of a source ID, --topic or --due.");
            }

            if (result.GetValue(id) is not { } sourceId)
            {
                await using var batchScope = context.Scope();
                var batch = await batchScope.ServiceProvider.GetRequiredService<RunBatchHandler>().HandleAsync(
                    new RunBatch(batchTopic, batchDue, result.GetValue(limit), result.GetValue(dryRun), result.GetValue(full)), cancellationToken);
                context.Write(result.GetValue(CommandTree.Json), new
                {
                    sources = batch.Entries.Select(e => new
                    {
                        source = e.Source.Id,
                        name = e.Source.Name,
                        result = e.Outcome.Result.ToString().ToLowerInvariant(),
                        events = e.Outcome.Count,
                        error = e.Outcome.Error,
                    }),
                    skipped = batch.Skipped.Select(s => new { source = s.Id, attention = s.Attention }),
                    succeeded = batch.Succeeded,
                    failed = batch.Failed,
                }, BatchText(batch, batchDue));
                return batch.Failed == 0 ? ExitCodes.Success : batch.Succeeded == 0 ? ExitCodes.Failure : ExitCodes.PartialBatch;
            }

            await using var scope = context.Scope();
            var report = await scope.ServiceProvider.GetRequiredService<RunJobHandler>()
                .HandleAsync(new RunJob(sourceId, result.GetValue(limit), result.GetValue(dryRun), result.GetValue(full)), cancellationToken);
            var run = report.Run;
            if (run.Result == RunResult.Failed)
            {
                context.WriteError($"fonti: {run.Error}");
            }

            context.Write(result.GetValue(CommandTree.Json), new
            {
                run = run.Id,
                source = report.Source.Id,
                result = run.Result.ToString().ToLowerInvariant(),
                events = run.Count,
                path = run.OutputPath,
                truncated = run.Truncated,
                dryRun = report.DryRun,
                nothingNew = report.NothingNew,
                attention = report.Attention,
                leftOut = run.LeftOut,
                notes = run.Notes,
                sample = report.Sample,
                error = run.Error,
            }, Text(report, result.GetValue(limit)));
            return run.Result == RunResult.Failed ? ExitCodes.Failure : ExitCodes.Success;
        });
        return command;
    }

    private static string Text(JobReport report, int? limit)
    {
        var run = report.Run;
        var attention = report.Attention is { } reason
            ? $"{report.Source.Id} needs attention: {reason}. Batches skip it until you clear it with: fonti source {report.Source.Id} --clear"
            : null;
        if (run.Result == RunResult.Failed)
        {
            return string.Join(Environment.NewLine, new[] { $"{run.Id} failed after {Events(run.Count)}. No file was written.", attention }.OfType<string>());
        }

        List<string> lines =
        [
            report.DryRun ? $"Found {Events(run.Count)}. Nothing was written, because this was a dry run."
                : run.Count == 0 && report.NothingNew ? "Nothing is new since the last run, so no file was written."
                : run.Count == 0 ? "Found no events, so no file was written."
                : $"Wrote {Events(run.Count)} to {run.OutputPath}.",
        ];
        if (report.DryRun)
        {
            lines.AddRange(report.Sample.Select(e => "  " + TextTable.OneLine(string.Join(" · ", new[] { e.Title ?? e.ExternalId, e.Start, e.Venue }.Where(p => p is not null)))));
        }

        if (run.LeftOut.Values.Sum() is > 0 and var left)
        {
            var reasons = LeftOutBecause.Order.Concat(run.LeftOut.Keys.Except(LeftOutBecause.Order))
                .Where(reason => run.LeftOut.GetValueOrDefault(reason) > 0)
                .Select(reason => $"{run.LeftOut[reason]} {reason}");
            lines.Add($"Left out {left}: {string.Join(", ", reasons)}.");
        }

        if (run.Notes.Count > 0)
        {
            lines.Add($"{run.Notes.Count} values broke Oggio's rules and were left out. See them with: fonti run {report.Source.Id} --json");
        }

        if (run.Truncated)
        {
            lines.Add($"Stopped at the limit of {Events(limit ?? run.Count)}.");
        }

        if (attention is not null)
        {
            lines.Add(attention);
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>A summary line, then each source with its result and event count (L2-016).</summary>
    private static string BatchText(BatchReport batch, bool due)
    {
        var skipped = batch.Skipped.Select(s => $"Skipped {s.Id}, which needs attention: {s.Attention}. Clear it with: fonti source {s.Id} --clear");
        return string.Join(Environment.NewLine, skipped.Prepend(Ran(batch, due)));
    }

    private static string Ran(BatchReport batch, bool due)
    {
        if (batch.Entries.Count == 0)
        {
            return due ? "No source is due." : batch.Skipped.Count > 0 ? "No source ran." : "No approved source is in this topic.";
        }

        var counts = new[] { (batch.Succeeded, "succeeded"), (batch.Failed, "failed") }.Where(c => c.Item1 > 0).Select(c => $"{c.Item1} {c.Item2}");
        var summary = $"Ran {(batch.Entries.Count == 1 ? "1 source" : $"{batch.Entries.Count} sources")}: {string.Join(", ", counts)}.";
        var table = TextTable.Format(
            ["Source", "Name", "Result", "Events"],
            batch.Entries.Select(e => (
                new[] { e.Source.Id, e.Source.Name, RunsCommand.Words(e.Outcome.Result), e.Outcome.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                e.Outcome.Error)));
        return summary + Environment.NewLine + table;
    }

    private static string Events(int count) => count == 1 ? "1 event" : $"{count} events";
}
