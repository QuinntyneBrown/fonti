using System.CommandLine;
using Fonti.Application.Runs;
using Fonti.Domain.Events;
using Fonti.Domain.Runs;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti run: runs a source's adapter and writes its events (L2-015). Running a topic or what is due comes with the scheduling slice.</summary>
internal static class RunCommand
{
    public static Command Build(CliContext context)
    {
        var id = new Argument<string?>("source-id") { Description = "The source to run", Arity = ArgumentArity.ZeroOrOne };
        var limit = new Option<int?>("--limit") { Description = "Stop after this many events, and mark the run truncated" };
        var dryRun = new Option<bool>("--dry-run") { Description = "Fetch and read as usual, show the first events, but write no file" };
        var full = new Option<bool>("--full") { Description = "Read and write every event, not only what changed since the last run" };
        var command = new Command("run", "Run a source, a topic or every source that is due")
        {
            id,
            limit,
            dryRun,
            full,
            new Option<string>("--topic") { Description = "Run every approved source in this topic" },
            new Option<bool>("--due") { Description = "Run every source whose schedule is due" },
        };
        command.SetAction(async (result, cancellationToken) =>
        {
            if (result.GetValue(id) is not { } sourceId)
            {
                context.WriteError("fonti run --topic and --due are not available yet. Run one source: fonti run <source-id>");
                return ExitCodes.Failure;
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
        if (run.Result == RunResult.Failed)
        {
            return $"{run.Id} failed after {Events(run.Count)}. No file was written.";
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

        return string.Join(Environment.NewLine, lines);
    }

    private static string Events(int count) => count == 1 ? "1 event" : $"{count} events";
}
