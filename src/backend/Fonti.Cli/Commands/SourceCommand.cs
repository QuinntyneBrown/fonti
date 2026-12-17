using System.CommandLine;
using System.Globalization;
using Fonti.Application;
using Fonti.Application.Adapters;
using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti source: shows everything recorded about one source (L2-008), and sets the largest response to read (L2-029).</summary>
internal static class SourceCommand
{
    public static Command Build(CliContext context, Argument<string> id)
    {
        var maxSize = new Option<int?>("--max-size")
        {
            Description = $"The largest response to read from it, in MB: {Source.DefaultMaxSize} unless you raise it, up to {Source.LargestMaxSize}",
        };
        var map = new Option<string[]>("--map")
        {
            Description = "Set a field of the source's mapping, written as name=value, such as items=data.events. An empty value removes the field",
        };
        var clear = new Option<bool>("--clear") { Description = "Say the source no longer needs attention, so that batches run it again" };
        var command = new Command("source", "Show one source, change its mapping, or change how much is read from it") { id, maxSize, map, clear };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            if (result.GetValue(clear))
            {
                var needed = false;
                var cleared = await scope.ServiceProvider.GetRequiredService<ISourceStore>()
                    .ChangeAsync(result.GetRequiredValue(id), s => needed = s.ClearAttention(), cancellationToken) ?? throw new SourceNotFoundException();
                context.Write(
                    result.GetValue(CommandTree.Json),
                    new { id = cleared.Id, cleared = needed },
                    needed ? $"{cleared.Id} no longer needs attention. Batches run it again." : $"{cleared.Id} does not need attention.");
                return ExitCodes.Success;
            }

            if (result.GetValue(map) is { Length: > 0 } fields)
            {
                var mapped = await scope.ServiceProvider.GetRequiredService<MapSourceHandler>()
                    .HandleAsync(new MapSource(result.GetRequiredValue(id), fields), cancellationToken);
                context.Write(
                    result.GetValue(CommandTree.Json),
                    new { id = mapped.Id, mapping = mapped.Mapping },
                    mapped.Mapping.Count == 0 ? $"{mapped.Id} has no mapping." : $"{mapped.Id}'s mapping: {Mapping(mapped)}.");
                return ExitCodes.Success;
            }

            if (result.GetValue(maxSize) is { } size)
            {
                if (size is < 1 or > Source.LargestMaxSize)
                {
                    throw new InvalidInputException($"The size must be from 1 to {Source.LargestMaxSize} MB.");
                }

                var changed = await scope.ServiceProvider.GetRequiredService<ISourceStore>()
                    .ChangeAsync(result.GetRequiredValue(id), s => s.LimitSize(size), cancellationToken) ?? throw new SourceNotFoundException();
                context.Write(result.GetValue(CommandTree.Json), new { id = changed.Id, maxSize = size }, $"{changed.Id} reads up to {size} MB a response.");
                return ExitCodes.Success;
            }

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
        attention = source.Attention,
        attentionSince = source.AttentionSince,
        everyMinutes = source.EveryMinutes,
        nextRunAt = source.NextRunAt,
        approvedAt = source.ApprovedAt,
        approvedBy = source.ApprovedBy?.KebabName(),
        approvalRules = source.ApprovalRules,
        waitsBecause = source.WaitsBecause,
        rejectedAt = source.RejectedAt,
        rejectedReason = source.RejectedReason,
        retiredAt = source.RetiredAt,
        topics = source.Topics.Select(t => t.Slug),
        description = source.Description,
        reason = source.Reason,
        access = source.Access.KebabName(),
        apiKeyEnv = source.ApiKey?.Name,
        adapter = source.Adapter,
        adapterTestedAt = source.AdapterTestedAt,
        mapping = source.Mapping,
        maxSize = source.MaxSize ?? Source.DefaultMaxSize,
        termsUrl = source.TermsUrl,
        terms = source.Terms?.KebabName(),
        termsQuote = source.TermsQuote,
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
            ("Needs attention", source.Attention is { } reason
                ? $"{reason}, since {Time(source.AttentionSince!.Value)}. Batches skip it. When it is fixed: fonti source {source.Id} --clear"
                : null),
            ("Runs every", source.Every is { } every ? ScheduleSourceHandler.Words(every) : null),
            ("Waits because", source.WaitsBecause),
            ("Approved", TimeOrNull(source.ApprovedAt)),
            ("Decided", source.ApprovedBy switch { ApprovedBy.Rule => "Approved by rule", ApprovedBy.Owner => "Approved by you", _ => null }),
            ("Rules passed", string.Join(". ", source.ApprovalRules)),
            ("Rejected", TimeOrNull(source.RejectedAt)),
            ("Retired", TimeOrNull(source.RetiredAt)),
            ("Rejected for", source.RejectedReason),
            ("Type", source.Type.KebabName()),
            ("Topics", string.Join(", ", source.Topics.Select(t => t.Slug))),
            ("Description", source.Description),
            ("Why included", source.Reason),
            ("Access", source.Access.KebabName()),
            ("API key in", source.ApiKey?.Name),
            ("Adapter", source.Adapter is { } adapter ? $"{adapter} · {(source.AdapterTestedAt is { } tested ? $"passed its test {Time(tested)}" : "not tested")}" : null),
            ("Mapping", source.Mapping.Count > 0 ? Mapping(source) : null),
            ("Largest read", source.MaxSize is { } mb ? $"{mb} MB" : null),
            ("Terms", source.TermsUrl?.AbsoluteUri),
            ("Terms say", Words(source.Terms)),
            ("They state", source.TermsQuote),
            ("robots.txt", source.RobotsVerdict),
            ("Rate limit", source.RateLimit),
            ("Found on", source.Origin?.AbsoluteUri),
            ("Sampled", TimeOrNull(source.SampledAt)),
        ];
        var lines = new List<string> { $"{source.Id}  {TextTable.OneLine(source.Name)}", string.Empty };
        lines.AddRange(details.Where(d => !string.IsNullOrEmpty(d.Value)).Select(d => $"{d.Label,-17}{TextTable.OneLine(d.Value!)}"));
        lines.AddRange([string.Empty, source.SampleNote ?? (source.Sample.Count == 0 ? "No sample items." : "Sample items")]);
        lines.AddRange(source.Sample.Select(i => "  " + TextTable.OneLine(string.Join(" · ",
            new[] { i.Title, i.Start is { } start ? Time(start) : null, i.Venue, i.Url }.Where(part => !string.IsNullOrEmpty(part))))));
        lines.AddRange([string.Empty, runs.Count == 0 ? "No runs yet." : RunsCommand.Table(runs)]);
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>The words with a capital, because here they start a line.</summary>
    private static string? Words(TermsVerdict? terms) => terms?.Words() is { } words ? char.ToUpperInvariant(words[0]) + words[1..] : null;

    private static string? TimeOrNull(DateTimeOffset? time) => time is { } at ? Time(at) : null;

    private static string Time(DateTimeOffset time) => time.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static string Mapping(Source source) => string.Join(", ", source.Mapping.Select(f => $"{f.Key}={f.Value}"));
}
