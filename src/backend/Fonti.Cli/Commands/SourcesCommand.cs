using System.CommandLine;
using Fonti.Application.Sources;
using Fonti.Domain;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti sources: lists the sources in the catalog (L2-008).</summary>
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
