using System.Text.Json;
using System.Text.Json.Nodes;
using Fonti.Application.Imports;
using Fonti.Domain.Events;
using Json.Schema;

namespace Fonti.Infrastructure.Imports;

/// <summary>Reads a Fonti file and checks it against Oggio's format, naming each problem by its JSON path (L2-021).</summary>
public sealed class EventFileReader : IEventFileReader
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static readonly EvaluationOptions Every = new() { OutputFormat = OutputFormat.List };

    private static readonly Lazy<JsonSchema> Schema = new(() =>
    {
        using var file = new StreamReader(typeof(EventFileReader).Assembly.GetManifestResourceStream("schema/oggio-events.schema.json")!);
        return JsonSchema.FromText(file.ReadToEnd());
    });

    public async Task<EventFile> ReadAsync(string path, CancellationToken cancellationToken)
    {
        JsonNode? document;
        try
        {
            await using var file = File.OpenRead(path);
            document = await JsonNode.ParseAsync(file, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false }, cancellationToken: cancellationToken);
        }
        catch (JsonException failure)
        {
            return new EventFile(path, [], [$"$ is not valid JSON{(failure.LineNumber is { } line ? $", from line {line + 1}" : string.Empty)}."]);
        }

        var result = Schema.Value.Evaluate(document, Every);
        if (!result.IsValid)
        {
            return new EventFile(path, [],
            [
                .. from detail in result.Details ?? []
                   where detail.Errors is not null
                   from error in detail.Errors!
                   select Describe(JsonPaths.From(detail.InstanceLocation.ToString()), error.Key, error.Value),
            ]);
        }

        var events = document!["events"]!.Deserialize<List<OggioEvent?>>(Web)!;
        List<string> problems = [.. Contradictions(document["events"]!.AsArray())];
        return problems.Count > 0 ? new EventFile(path, [], problems) : new EventFile(path, [.. events.OfType<OggioEvent>()], []);
    }

    private static string Describe(string path, string keyword, string message) => keyword switch
    {
        "pattern" when path.EndsWith(".url", StringComparison.Ordinal) || path.EndsWith(".image", StringComparison.Ordinal) => $"{path} must be an https:// address.",
        "pattern" => $"{path} must be a time with its offset, such as 2026-12-19T10:30:00-05:00.",
        "minLength" => $"{path} is blank.",
        "maxLength" => $"{path} is longer than 120 characters.",
        "type" => $"{path}: {message}",
        "" => $"{path} is not a field of Oggio's format.",
        _ => $"{path}: {message}",
    };

    /// <summary>What the schema cannot say: every event needs the externalId it is matched by, ends after it starts, and has its ages in order.</summary>
    private static IEnumerable<string> Contradictions(JsonArray events)
    {
        for (var index = 0; index < events.Count; index++)
        {
            var found = events[index]!;
            var path = $"$.events[{index}]";
            if (found["externalId"] is null)
            {
                yield return $"{path}.externalId is missing. Imports match events by it.";
            }

            if (found["start"] is { } start && found["end"] is { } end
                && DateTimeOffset.TryParse((string?)start, out var starts) && DateTimeOffset.TryParse((string?)end, out var ends) && ends < starts)
            {
                yield return $"{path}.end is before its start.";
            }

            if (found["ageMin"] is { } min && found["ageMax"] is { } max && (int)max < (int)min)
            {
                yield return $"{path}.ageMax is less than its ageMin.";
            }
        }
    }
}
