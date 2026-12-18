using System.Text.Json;
using Fonti.Application.Discovery;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>Adds the sources of a list, such as Oggio's sources.json, to a topic.</summary>
public sealed record ImportSources(string Path, string? Topic);

/// <summary>What an import of a source list did.</summary>
public sealed record SourceImportReport(Topic Topic, IReadOnlyList<Source> Added, IReadOnlyList<Source> AlreadyKnown, int Skipped);

/// <summary>Saves each source of a list as a proposed html source, without a request to any of them (L2-062).</summary>
public sealed class ImportSourcesHandler(ISourceStore sources)
{
    public const string NotASourceList = "Give a JSON file with a Sources list, such as Oggio's sources.json.";

    public async Task<SourceImportReport> HandleAsync(ImportSources command, CancellationToken cancellationToken)
    {
        var topic = DiscoverSourcesHandler.TopicNamed(command.Topic);
        var (found, skipped) = await ReadAsync(command.Path, cancellationToken);
        List<Source> added = [];
        List<Source> known = [];
        foreach (var source in found)
        {
            var saved = await sources.SaveAsync(source, topic, cancellationToken);
            (saved.Added ? added : known).Add(saved.Source);
        }

        return new SourceImportReport(topic, added, known, skipped);
    }

    /// <summary>Reads the whole list before anything is saved, so that a list that cannot be read saves nothing.</summary>
    private static async Task<(List<Source> Found, int Skipped)> ReadAsync(string path, CancellationToken cancellationToken)
    {
        JsonDocument document;
        try
        {
            await using var file = File.OpenRead(path);
            document = await JsonDocument.ParseAsync(file, cancellationToken: cancellationToken);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            throw new InvalidInputException(NotASourceList);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("Sources", out var list)
                || list.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidInputException(NotASourceList);
            }

            var reason = $"Imported from {System.IO.Path.GetFileName(path)}";
            List<Source> found = [];
            var skipped = 0;
            foreach (var entry in list.EnumerateArray())
            {
                if (SourceFrom(entry, reason) is { } source)
                {
                    found.Add(source);
                }
                else
                {
                    skipped++;
                }
            }

            return (found, skipped);
        }
    }

    private static Source? SourceFrom(JsonElement entry, string reason)
    {
        if (WebAddress(entry, "Url") is not { } url)
        {
            return null;
        }

        var terms = WebAddress(entry, "Terms");
        return new Source(VenueOf(entry) ?? url.Host, url, SourceType.Html)
        {
            Reason = reason,
            Access = SourceAccess.Open,

            // robots.txt is not a terms of use, so it is not kept as one.
            TermsUrl = terms is not null && !terms.AbsolutePath.EndsWith("/robots.txt", StringComparison.OrdinalIgnoreCase) ? terms : null,
        };
    }

    private static Uri? WebAddress(JsonElement entry, string name) =>
        entry.ValueKind == JsonValueKind.Object
        && entry.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
        && Uri.TryCreate(value.GetString(), UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp)
            ? url
            : null;

    private static string? VenueOf(JsonElement entry) =>
        entry.TryGetProperty("Venues", out var venues) && venues.ValueKind == JsonValueKind.Object
            ? venues.EnumerateObject().Select(venue => venue.Name.Trim()).FirstOrDefault(name => name.Length > 0)
            : null;
}
