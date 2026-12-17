using System.CommandLine;
using System.Globalization;
using Fonti.Application.Sources;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti topics: counts each topic's sources by state (L2-006).</summary>
internal static class TopicsCommand
{
    private static readonly SourceState[] States = Enum.GetValues<SourceState>();

    public static Command Build(CliContext context)
    {
        var command = new Command("topics", "List the topics with their sources in each state");
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var topics = await scope.ServiceProvider.GetRequiredService<ISourceStore>().ListTopicsAsync(cancellationToken);
            context.Write(
                result.GetValue(CommandTree.Json),
                topics.Select(t => new { id = t.Topic.Slug, name = t.Topic.Name, sources = States.ToDictionary(s => s.ToString(), t.Sources.GetValueOrDefault) }),
                topics.Count == 0 ? "No topics yet." : TextTable.Format(
                    ["ID", "NAME", .. States.Select(s => s.ToString().ToUpperInvariant())],
                    topics.Select(t => ((string[])
                    [
                        t.Topic.Slug, t.Topic.Name, .. States.Select(s => t.Sources.GetValueOrDefault(s).ToString(CultureInfo.InvariantCulture)),
                    ], (string?)null))));
            return ExitCodes.Success;
        });
        return command;
    }
}
