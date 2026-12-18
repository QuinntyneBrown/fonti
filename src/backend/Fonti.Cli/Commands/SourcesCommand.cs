using System.CommandLine;
using Fonti.Application.Sources;
using Fonti.Domain;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti sources: lists the sources in the catalog (L2-008), and imports a list of them (L2-062).</summary>
internal static class SourcesCommand
{
    private static readonly string[] Headings = ["ID", "NAME", "TYPE", "STATE", "TOPICS", "LAST RUN"];

    public static Command Build(CliContext context)
    {
        var topic = new Option<string>("--topic") { Description = "Only sources in this topic" };
        var state = new Option<string>("--state") { Description = "Only sources in this state" };
        state.AcceptOnlyFromAmong(StringComparer.OrdinalIgnoreCase, Enum.GetNames<SourceState>());
        var type = new Option<string>("--type") { Description = "Only sources of this type" };
        type.AcceptOnlyFromAmong(StringComparer.OrdinalIgnoreCase, [.. EnumNames.All<SourceType>()]);
        var attention = new Option<bool>("--attention") { Description = "Only sources that need attention" };
        var command = new Command("sources", "List the sources in the catalog") { topic, state, type, attention };
        command.SetAction(async (result, cancellationToken) =>
        {
            var filter = new SourceFilter
            {
                Topic = result.GetValue(topic),
                State = result.GetValue(state) is { } s ? Enum.Parse<SourceState>(s, ignoreCase: true) : null,
                Type = result.GetValue(type) is { } t ? EnumNames.Parse<SourceType>(t) : null,
                NeedsAttention = result.GetValue(attention),
            };
            await using var scope = context.Scope();
            var sources = await scope.ServiceProvider.GetRequiredService<ISourceStore>().ListAsync(filter, cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), sources.Select(View), Text(sources, filter));
            return ExitCodes.Success;
        });
        command.Subcommands.Add(Import(context));
        return command;
    }

    /// <summary>fonti sources import: adds the sources of a list, such as Oggio's, to a topic (L2-062).</summary>
    private static Command Import(CliContext context)
    {
        var file = new Argument<string>("file") { Description = "A JSON file with a Sources list, such as Oggio's sources.json" };
        var topic = new Option<string>("--topic") { Description = "The topic to add the sources to", Required = true };
        var command = new Command("import", "Add the sources of a list to a topic, as proposed sources") { file, topic };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var report = await scope.ServiceProvider.GetRequiredService<ImportSourcesHandler>().HandleAsync(
                new ImportSources(result.GetRequiredValue(file), result.GetValue(topic)), cancellationToken);
            context.Write(
                result.GetValue(CommandTree.Json),
                new
                {
                    topic = report.Topic.Slug,
                    added = report.Added.Count,
                    alreadyKnown = report.AlreadyKnown.Count,
                    skipped = report.Skipped,
                    sources = report.Added.Concat(report.AlreadyKnown).Select(s => s.Id).Order(StringComparer.Ordinal),
                },
                $"Added {report.Added.Count}, already in the catalog {report.AlreadyKnown.Count}, skipped {report.Skipped}."
                    + (report.Added.Count > 0 ? $" Review them with: fonti sources --topic {report.Topic.Slug} --state proposed" : string.Empty));
            return ExitCodes.Success;
        });
        return command;
    }

    private static object View(SourceSummary summary) => new
    {
        id = summary.Source.Id,
        name = summary.Source.Name,
        url = summary.Source.EntryUrl,
        type = summary.Source.Type.KebabName(),
        state = summary.Source.State.ToString(),
        attention = summary.Source.Attention,
        topics = Topics(summary.Source),
        lastRun = summary.LastRun?.ToString(),
    };

    private static string Text(IReadOnlyList<SourceSummary> sources, SourceFilter filter)
    {
        if (sources.Count == 0)
        {
            return filter.IsEmpty ? "No sources yet." : "No sources match.";
        }

        return TextTable.Format(Headings, sources.Select(s => (new[]
        {
            s.Source.Id,
            s.Source.Name,
            s.Source.Type.KebabName(),
            s.Source.NeedsAttention ? "Needs attention" : s.Source.State.ToString(),
            string.Join(", ", Topics(s.Source)),
            s.LastRun is { } last ? RunsCommand.Words(last) : "Never",
        }, s.Source.Attention)));
    }

    private static IEnumerable<string> Topics(Source source) => source.Topics.Select(t => t.Slug).Order(StringComparer.Ordinal);
}
