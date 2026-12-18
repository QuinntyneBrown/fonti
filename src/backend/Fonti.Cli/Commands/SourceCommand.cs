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

/// <summary>
/// fonti source: shows everything recorded about one source (L2-008), sets the largest response to read (L2-029),
/// and sets the owner's marks: favourite, rating, tags, note and visibility (L2-063).
/// </summary>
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
        var favourite = new Option<string>("--favourite") { Description = "Mark it a favourite, or not: on or off" };
        favourite.AcceptOnlyFromAmong("on", "off");
        var rating = new Option<string>("--rating") { Description = "Rate it from 1 to 5 stars, or none to clear the rating" };
        rating.AcceptOnlyFromAmong("1", "2", "3", "4", "5", "none");
        var tag = new Option<string[]>("--tag") { Description = "Add a tag: 1 to 60 letters, digits, spaces or hyphens. Repeat it for more" };
        var untag = new Option<string[]>("--untag") { Description = "Remove a tag. Repeat it for more" };
        var note = new Option<string>("--note") { Description = "Your note on it, up to 2,000 characters. An empty note removes it" };
        var visibility = new Option<string>("--visibility") { Description = "Whether what it holds may be shared: public, private or unknown" };
        visibility.AcceptOnlyFromAmong("public", "private", "unknown");
        var command = new Command("source", "Show one source, change its mapping, its marks, or how much is read from it")
        {
            id, maxSize, map, clear, favourite, rating, tag, untag, note, visibility,
        };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var marks = new MarkChanges(
                result.GetValue(favourite), result.GetValue(rating), result.GetValue(tag) ?? [], result.GetValue(untag) ?? [],
                result.GetValue(note), result.GetValue(visibility));
            if (marks.Any)
            {
                var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
                var marked = await scope.ServiceProvider.GetRequiredService<ISourceStore>()
                    .ChangeAsync(result.GetRequiredValue(id), s => marks.Apply(s, now), cancellationToken) ?? throw new SourceNotFoundException();
                context.Write(result.GetValue(CommandTree.Json), MarksView(marked), $"{marked.Id}  {MarksText(marked)}");
                return ExitCodes.Success;
            }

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
        favourite = source.Favourite,
        rating = source.Rating,
        tags = source.Tags,
        note = source.Note,
        visibility = source.Visibility.KebabName(),
        runs = runs.Select(RunsCommand.View),
    };

    private static object MarksView(Source source) => new
    {
        id = source.Id,
        favourite = source.Favourite,
        rating = source.Rating,
        tags = source.Tags,
        note = source.Note,
        visibility = source.Visibility.KebabName(),
    };

    /// <summary>Such as "Favourite · 4 stars · #library, #peel · Private · Has a note".</summary>
    private static string MarksText(Source source) => string.Join(" · ", new[]
    {
        source.Favourite ? "Favourite" : "Not a favourite",
        source.Rating is { } stars ? (stars == 1 ? "1 star" : $"{stars} stars") : "Not rated",
        source.Tags.Count > 0 ? string.Join(", ", source.Tags.Select(t => "#" + t)) : "No tags",
        source.Visibility switch { Visibility.Public => "Public", Visibility.Private => "Private", _ => "Visibility not decided" },
        string.IsNullOrEmpty(source.Note) ? "No note" : "Has a note",
    }.Select(TextTable.OneLine));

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
            ("Your marks", MarksText(source)),
            ("Your note", source.Note),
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

    /// <summary>The marks the owner asked to change, checked before any is changed.</summary>
    private sealed record MarkChanges(string? Favourite, string? Rating, string[] Tags, string[] Untags, string? Note, string? Visibility)
    {
        public bool Any => Favourite is not null || Rating is not null || Tags.Length > 0 || Untags.Length > 0 || Note is not null || Visibility is not null;

        public void Apply(Source source, DateTimeOffset now)
        {
            if (Favourite is not null)
            {
                source.MarkFavourite(Favourite == "on");
            }

            Refuse(Rating is null ? null : source.Rate(Rating == "none" ? null : int.Parse(Rating, CultureInfo.InvariantCulture)));
            foreach (var tag in Tags)
            {
                Refuse(source.Tag(tag));
            }

            foreach (var tag in Untags)
            {
                Refuse(source.Untag(tag));
            }

            Refuse(Note is null ? null : source.WriteNote(Note, now));
            if (Visibility is not null)
            {
                source.SetVisibility(Enum.Parse<Visibility>(Visibility, ignoreCase: true));
            }
        }

        /// <summary>A refusal stops the command before the catalog is saved, so nothing changes.</summary>
        private static void Refuse(string? refusal)
        {
            if (refusal is not null)
            {
                throw new InvalidInputException(refusal);
            }
        }
    }
}
