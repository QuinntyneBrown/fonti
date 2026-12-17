using System.CommandLine;
using System.Globalization;
using Fonti.Application.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti schedule: sets how often a source runs while fonti serve runs, or with fonti run --due (L2-018).</summary>
internal static class ScheduleCommand
{
    public static Command Build(CliContext context, Argument<string> id)
    {
        var every = new Option<string>("--every") { Description = "The interval, such as 6h; at least 15m. off stops the schedule", Required = true };
        var command = new Command("schedule", "Run a source on an interval") { id, every };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var source = await scope.ServiceProvider.GetRequiredService<ScheduleSourceHandler>()
                .HandleAsync(new ScheduleSource(result.GetRequiredValue(id), result.GetRequiredValue(every)), cancellationToken);
            var next = source.NextRunAt;
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
            context.Write(result.GetValue(CommandTree.Json), new { id = source.Id, everyMinutes = source.EveryMinutes, nextRunAt = next }, source.Every is not { } interval
                ? $"{source.Id} no longer runs on a schedule."
                : $"{source.Id} runs every {ScheduleSourceHandler.Words(interval)}. "
                    + (next <= now ? "It is due now." : $"It is next due at {next!.Value.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC.")
                    + " It runs while fonti serve is running, or with fonti run --due.");
            return ExitCodes.Success;
        });
        return command;
    }
}
