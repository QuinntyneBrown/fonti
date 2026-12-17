using System.CommandLine;
using System.Globalization;
using Fonti.Application.Runs;
using Fonti.Domain.Runs;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti runs: lists the last 50 runs (L2-036).</summary>
internal static class RunsCommand
{
    private static readonly string[] Headings = ["ID", "KIND", "SOURCE OR TOPIC", "STARTED", "TOOK", "RESULT", "COUNT", "REQUESTS"];

    public static Command Build(CliContext context)
    {
        var failed = new Option<bool>("--failed") { Description = "Only failed runs" };
        var source = new Option<string>("--source") { Description = "Only runs of this source" };
        var command = new Command("runs", "List job runs") { failed, source };
        command.SetAction(async (result, cancellationToken) =>
        {
            var filter = new RunFilter { SourceId = result.GetValue(source), FailedOnly = result.GetValue(failed) };
            await using var scope = context.Scope();
            var runs = await scope.ServiceProvider.GetRequiredService<IRunStore>().ListAsync(filter, cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), runs.Select(View), Text(runs, filter));
            return ExitCodes.Success;
        });
        return command;
    }

    /// <summary>The runs as a table, with each error under its run.</summary>
    internal static string Table(IEnumerable<Run> runs) => TextTable.Format(Headings, runs.Select(run => (new[]
    {
        run.Id,
        run.Kind.ToString(),
        run.SourceId ?? run.Topic ?? "—",
        run.StartedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        run.EndedAt is { } ended ? Duration(ended - run.StartedAt) : "—",
        Words(run.Result),
        run.Count.ToString(CultureInfo.InvariantCulture),
        run.Requests.ToString(CultureInfo.InvariantCulture),
    }, run.Error)));

    internal static string Words(RunResult result) => result == RunResult.NothingNew ? "Nothing new" : result.ToString();

    internal static object View(Run run) => new
    {
        id = run.Id,
        kind = run.Kind.ToString(),
        source = run.SourceId,
        topic = run.Topic,
        startedAt = run.StartedAt,
        endedAt = run.EndedAt,
        result = run.Result.ToString(),
        count = run.Count,
        requests = run.Requests,
        outputPath = run.OutputPath,
        error = run.Error,
    };

    private static string Text(IReadOnlyList<Run> runs, RunFilter filter)
    {
        if (runs.Count == 0)
        {
            return filter is { SourceId: null, FailedOnly: false } ? "No runs yet." : "No runs match.";
        }

        return Table(runs);
    }

    /// <summary>Such as "38 s", "1 min 4 s" or "2 h 5 min", as the web interface shows it.</summary>
    private static string Duration(TimeSpan time) => time switch
    {
        { TotalMinutes: < 1 } => $"{time.Seconds} s",
        { TotalHours: < 1 } => $"{time.Minutes} min {time.Seconds} s",
        _ => $"{(int)time.TotalHours} h {time.Minutes} min",
    };
}
