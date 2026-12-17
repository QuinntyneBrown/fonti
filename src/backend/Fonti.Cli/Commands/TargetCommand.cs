using System.CommandLine;
using Fonti.Application.Imports;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti target add: saves a database to import events into (L2-022).</summary>
internal static class TargetCommand
{
    public static Command Build(CliContext context)
    {
        var name = new Argument<string>("name") { Description = "The target's name" };
        var kind = new Option<string>("--kind") { Description = "sqlite, postgres or sqlserver", Required = true };
        var path = new Option<string>("--path") { Description = "The SQLite file" };
        var connectionEnv = new Option<string>("--connection-env") { Description = "The environment variable holding the connection string" };
        var add = new Command("add", "Add an import target") { name, kind, path, connectionEnv };
        add.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var target = await scope.ServiceProvider.GetRequiredService<AddTargetHandler>().HandleAsync(
                new AddTarget(result.GetRequiredValue(name), result.GetValue(kind), result.GetValue(path), result.GetValue(connectionEnv)),
                cancellationToken);
            context.Write(
                result.GetValue(CommandTree.Json),
                new { name = target.Name, kind = target.Kind, path = target.Path, connectionEnv = target.ConnectionEnv },
                $"Added the import target {target.Name}, "
                    + (target.Path is { } file ? $"the SQLite file {file}." : $"a {target.Kind} database whose connection string is in {target.ConnectionEnv}.")
                    + $" Import into it with: fonti import <file-or-folder> --target {target.Name}");
            return ExitCodes.Success;
        });
        return new Command("target", "Manage the databases that events are imported into") { add };
    }
}
