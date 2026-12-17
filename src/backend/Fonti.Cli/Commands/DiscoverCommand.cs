using System.CommandLine;
using Fonti.Application.Discovery;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti discover: finds sources for a topic or a profile and proposes them (L2-001).</summary>
internal static class DiscoverCommand
{
    public static Command Build(CliContext context)
    {
        var defaults = new DiscoverSources();
        var topic = new Argument<string?>("topic") { Description = "The topic to search for", Arity = ArgumentArity.ZeroOrOne };
        var profile = new Option<string>("--profile") { Description = "The profile whose seed queries guide the search" };
        var limit = Number("--limit", "The most new sources to propose", defaults.Limit);
        var maxRequests = Number("--max-requests", $"Stop after this many requests, up to {DiscoverSources.MostRequests}", defaults.MaxRequests);
        var maxMinutes = Number("--max-minutes", $"Stop after this many minutes, up to {DiscoverSources.MostMinutes}", defaults.MaxMinutes);
        var command = new Command("discover", "Find sources for a topic or a profile and propose them") { topic, profile, limit, maxRequests, maxMinutes };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var report = await scope.ServiceProvider.GetRequiredService<DiscoverSourcesHandler>().HandleAsync(new DiscoverSources
            {
                Topic = result.GetValue(topic),
                ProfileId = result.GetValue(profile),
                Limit = result.GetValue(limit),
                MaxRequests = result.GetValue(maxRequests),
                MaxMinutes = result.GetValue(maxMinutes),
            }, cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), View(report), Text(report));
            if (report.Run.Result != RunResult.Failed)
            {
                return ExitCodes.Success;
            }

            context.WriteError($"fonti: {report.Run.Error}");
            return ExitCodes.Failure;
        });
        return command;
    }

    private static Option<int> Number(string name, string description, int value) =>
        new(name) { Description = description, DefaultValueFactory = _ => value };

    private static object View(DiscoveryReport report) => new
    {
        run = report.Run.Id,
        topic = report.Topic.Slug,
        added = report.Added.Select(s => s.Id),
        approved = Approved(report).Select(s => s.Id),
        alreadyInCatalog = report.AlreadyKnown.Select(s => s.Id),
        rejected = report.Rejected.Select(r => new { url = r.Url, reason = r.Rejection }),
        limitReached = report.LimitReached,
        error = report.Run.Error,
    };

    private static IEnumerable<Source> Approved(DiscoveryReport report) => report.Added.Where(s => s.State == SourceState.Approved);

    private static string Text(DiscoveryReport report)
    {
        List<string> lines = [$"Added {report.Added.Count}, already in the catalog {report.AlreadyKnown.Count}, rejected {report.Rejected.Count}."];
        if (report.LimitReached)
        {
            lines.Add("Stopped at the discovery limit.");
        }

        var approved = Approved(report).Count();
        if (approved > 0)
        {
            lines.Add($"Approved {approved} by rule. To see them: fonti sources --topic {report.Topic.Slug} --state Approved");
        }

        if (report.Added.Count > approved)
        {
            lines.Add($"To see them: fonti sources --topic {report.Topic.Slug} --state Proposed");
        }

        return string.Join(Environment.NewLine, lines);
    }
}
