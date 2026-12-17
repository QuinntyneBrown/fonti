using System.CommandLine;
using System.Globalization;
using Fonti.Application;
using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti source: shows everything recorded about one source (L2-008).</summary>
internal static class SourceCommand
{
    public static Command Build(CliContext context, Argument<string> id)
    {
        var command = new Command("source", "Show one source") { id };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var source = await scope.ServiceProvider.GetRequiredService<ISourceStore>().FindAsync(result.GetRequiredValue(id), cancellationToken)
                ?? throw new SourceNotFoundException();
            var runs = await scope.ServiceProvider.GetRequiredService<IRunStore>()
                .ListAsync(new RunFilter { SourceId = source.Id, Limit = 10 }, cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), View(source, runs), Text(source, runs));
            return ExitCodes.Success;
        });
        return command;
    }

    private static object View(Source source, IReadOnlyList<Run> runs) => new
    {
        id = source.Id,
        name = source.Name,
        url = source.EntryUrl,
        type = source.Type.KebabName(),
        state = source.State.ToString(),
        approvedAt = source.ApprovedAt,
        rejectedAt = source.RejectedAt,
        rejectedReason = source.RejectedReason,
        retiredAt = source.RetiredAt,
        topics = source.Topics.Select(t => t.Slug),
        description = source.Description,
        reason = source.Reason,
        access = source.Access.KebabName(),
        apiKeyEnv = source.ApiKey?.Name,
        termsUrl = source.TermsUrl,
        terms = source.Terms?.KebabName(),
        robots = source.RobotsVerdict,
        rateLimit = source.RateLimit,
        origin = source.Origin,
        sampledAt = source.SampledAt,
        sample = source.Sample,
        sampleNote = source.SampleNote,
        runs = runs.Select(RunsCommand.View),
    };

    private static string Text(Source source, IReadOnlyList<Run> runs)
    {
        (string Label, string? Value)[] details =
        [
            ("Address", source.EntryUrl.AbsoluteUri),
            ("State", source.State.ToString()),
            ("Approved", TimeOrNull(source.ApprovedAt)),
            ("Rejected", TimeOrNull(source.RejectedAt)),
            ("Retired", TimeOrNull(source.RetiredAt)),
            ("Rejected for", source.RejectedReason),
            ("Type", source.Type.KebabName()),
            ("Topics", string.Join(", ", source.Topics.Select(t => t.Slug))),
            ("Description", source.Description),
            ("Why included", source.Reason),
            ("Access", source.Access.KebabName()),
            ("API key in", source.ApiKey?.Name),
            ("Terms", source.TermsUrl?.AbsoluteUri),
            ("Terms say", Words(source.Terms)),
            ("robots.txt", source.RobotsVerdict),
            ("Rate limit", source.RateLimit),
            ("Found on", source.Origin?.AbsoluteUri),
            ("Sampled", TimeOrNull(source.SampledAt)),
        ];
        var lines = new List<string> { $"{source.Id}  {TextTable.OneLine(source.Name)}", string.Empty };
        lines.AddRange(details.Where(d => !string.IsNullOrEmpty(d.Value)).Select(d => $"{d.Label,-14}{TextTable.OneLine(d.Value!)}"));
        lines.AddRange([string.Empty, source.SampleNote ?? (source.Sample.Count == 0 ? "No sample items." : "Sample items")]);
        lines.AddRange(source.Sample.Select(i => "  " + TextTable.OneLine(string.Join(" · ",
            new[] { i.Title, i.Start is { } start ? Time(start) : null, i.Venue, i.Url }.Where(part => !string.IsNullOrEmpty(part))))));
        lines.AddRange([string.Empty, runs.Count == 0 ? "No runs yet." : RunsCommand.Table(runs)]);
        return string.Join(Environment.NewLine, lines);
    }

    private static string? Words(TermsVerdict? terms) => terms switch
    {
        TermsVerdict.Allows => "Allow automated access",
        TermsVerdict.Silent => "Say nothing about automated access",
        TermsVerdict.Forbids => "Forbid automated access",
        _ => null,
    };

    private static string? TimeOrNull(DateTimeOffset? time) => time is { } at ? Time(at) : null;

    private static string Time(DateTimeOffset time) => time.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
