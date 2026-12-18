using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fonti.Application.Imports;
using Fonti.Domain.Events;
using Json.Schema;

namespace Fonti.Infrastructure.Imports;

/// <summary>
/// Reads a Fonti file one event at a time and checks it against Oggio's format, naming each problem by its
/// JSON path (L2-021). It holds one event at a time, so a file of any size needs little memory (L2-032).
/// </summary>
public sealed class EventFileReader : IEventFileReader
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static readonly EvaluationOptions Every = new() { OutputFormat = OutputFormat.List };

    private static readonly Lazy<JsonSchema> Schema = new(() =>
    {
        using var file = new StreamReader(typeof(EventFileReader).Assembly.GetManifestResourceStream("schema/oggio-events.schema.json")!);
        return JsonSchema.FromText(file.ReadToEnd());
    });

    public async Task<IReadOnlyList<string>> CheckAsync(string path, CancellationToken cancellationToken)
    {
        List<string> problems = [];
        await foreach (var _ in ScanAsync(path, problems.Add, cancellationToken))
        {
        }

        return problems;
    }

    public async IAsyncEnumerable<OggioEvent> ReadAsync(string path, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? problem = null;
        await foreach (var found in ScanAsync(path, found => problem ??= found, cancellationToken))
        {
            if (problem is not null)
            {
                break;
            }

            yield return found.Deserialize<OggioEvent>(Web)!;
        }

        if (problem is not null)
        {
            throw new InvalidDataException($"The file no longer fits Oggio's format: {problem}");
        }
    }

    /// <summary>The events that fit Oggio's format, in order; every problem found goes to <paramref name="report"/>.</summary>
    private static async IAsyncEnumerable<JsonNode> ScanAsync(string path, Action<string> report, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var file = File.OpenRead(path);
        var json = new EventStream(file);
        while (true)
        {
            EventStream.Step step;
            try
            {
                step = json.Next();
            }
            catch (JsonException failure)
            {
                report($"$ is not valid JSON{(failure.LineNumber is { } line ? $", from line {line + 1}" : string.Empty)}.");
                yield break;
            }

            switch (step)
            {
                case EventStream.Step.NeedMore:
                    await json.ReadMoreAsync(cancellationToken);
                    break;
                case EventStream.Step.Event:
                    var index = json.Events++;
                    List<string> problems = [.. Problems(json.Found, index)];
                    problems.ForEach(report);
                    if (problems.Count == 0)
                    {
                        yield return json.Found!;
                    }

                    break;
                default:
                    foreach (var problem in Describe(Schema.Value.Evaluate(json.Root, Every)))
                    {
                        report(problem);
                    }

                    yield break;
            }
        }
    }

    /// <summary>
    /// One event checked as the only event of a file, so the schema reports it as it would in the whole file;
    /// then what the schema cannot say.
    /// </summary>
    private static IEnumerable<string> Problems(JsonNode? found, int index)
    {
        var alone = new JsonArray(found);
        var result = Schema.Value.Evaluate(new JsonObject { ["events"] = alone }, Every);
        alone.Clear();
        var path = $"$.events[{index}]";
        return result.IsValid
            ? Contradictions(found!, path)
            : Describe(result).Select(problem => problem.StartsWith("$.events[0]", StringComparison.Ordinal) ? path + problem["$.events[0]".Length..] : problem);
    }

    private static IEnumerable<string> Describe(EvaluationResults result) =>
        from detail in result.Details ?? []
        where detail.Errors is not null
        from error in detail.Errors!
        select Describe(JsonPaths.From(detail.InstanceLocation.ToString()), error.Key, error.Value);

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
    private static IEnumerable<string> Contradictions(JsonNode found, string path)
    {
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
