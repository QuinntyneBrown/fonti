using System.CommandLine;
using Fonti.Application.Adapters;
using Fonti.Application.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti run: refuses a source that may not run (L2-010, L2-014). Running one arrives with the job slice.</summary>
internal static class RunCommand
{
    public static Command Build(CliContext context)
    {
        var id = new Argument<string?>("source-id") { Description = "The source to run", Arity = ArgumentArity.ZeroOrOne };
        var command = new Command("run", "Run a source, a topic or every source that is due")
        {
            id,
            new Option<string>("--topic") { Description = "Run every approved source in this topic" },
            new Option<bool>("--due") { Description = "Run every source whose schedule is due" },
            new Option<bool>("--dry-run") { Description = "Fetch and map, but write no file" },
        };
        command.SetAction(async (result, cancellationToken) =>
        {
            if (result.GetValue(id) is { } sourceId)
            {
                await using var scope = context.Scope();
                RunGate.Check(
                    await scope.ServiceProvider.GetRequiredService<ISourceStore>().FindAsync(sourceId, cancellationToken) ?? throw new SourceNotFoundException(),
                    scope.ServiceProvider.GetRequiredService<IAdapters>());
            }

            context.WriteError("fonti run is not available yet.");
            return ExitCodes.Failure;
        });
        return command;
    }
}
