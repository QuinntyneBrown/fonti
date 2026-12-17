using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fonti.Domain.Profiles;
using Json.Schema;

namespace Fonti.Infrastructure.Profiles;

/// <summary>Checks a profile against profile.schema.json, and for what a schema cannot say.</summary>
internal static partial class ProfileReader
{
    private static readonly JsonDocumentOptions Strict = new() { AllowDuplicateProperties = false };

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static readonly EvaluationOptions Every = new() { OutputFormat = OutputFormat.List };

    private static readonly Lazy<JsonSchema> Schema = new(() =>
    {
        using var file = new StreamReader(typeof(ProfileReader).Assembly.GetManifestResourceStream("schema/profile.schema.json")!);
        return JsonSchema.FromText(file.ReadToEnd());
    });

    /// <summary>The profile, or else its problems, each starting with its JSON path.</summary>
    public static (Profile? Profile, IReadOnlyList<string> Problems) Read(string text, string id)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text, Strict);
        }
        catch (JsonException failure)
        {
            return (null, [$"$ is not valid JSON{(failure.LineNumber is { } line ? $", from line {line + 1}" : string.Empty)}."]);
        }

        using (document)
        {
            var problems = AgainstSchema(document.RootElement);
            if (problems.Count > 0)
            {
                return (null, problems);
            }

            var profile = document.RootElement.Deserialize<Profile>(Web)!;
            problems = [.. Contradictions(profile, id)];
            return problems.Count > 0 ? (null, problems) : (profile, []);
        }
    }

    /// <summary>A valid profile with only the value of autoApprove replaced, so that the owner's layout stays.</summary>
    public static byte[] WithAutoApprove(string text, bool isOn)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var reader = new Utf8JsonReader(bytes);
        while (reader.Read())
        {
            if (reader is { TokenType: JsonTokenType.PropertyName, CurrentDepth: 1 } && reader.ValueTextEquals("autoApprove"))
            {
                reader.Read();
                return [.. bytes[..(int)reader.TokenStartIndex], .. isOn ? "true"u8 : "false"u8, .. bytes[(int)reader.BytesConsumed..]];
            }
        }

        throw new InvalidOperationException("The profile has no autoApprove.");
    }

    private static List<string> AgainstSchema(JsonElement profile)
    {
        var result = Schema.Value.Evaluate(profile, Every);
        return result.IsValid ? [] :
        [
            .. from detail in result.Details
               where detail.Errors is not null
               from error in detail.Errors!
               from problem in Describe(JsonPath(detail.InstanceLocation.ToString()), error.Key, error.Value, detail.SchemaLocation.ToString())
               select problem,
        ];
    }

    private static IEnumerable<string> Describe(string path, string keyword, string message, string rule) => keyword switch
    {
        "required" => Quoted().Matches(message).Select(name => $"{path}.{name.Groups[1].Value} is missing."),
        "pattern" when rule.EndsWith("/$defs/id", StringComparison.Ordinal) => [$"{path} can have only lowercase letters, digits and single hyphens."],
        "pattern" when rule.EndsWith("/$defs/text", StringComparison.Ordinal) => [$"{path} is blank."],
        "pattern" => [$"{path} must contain {{municipality}}."],
        // The schema false, which only additionalProperties uses.
        "" => [$"{path} is not a known property."],
        _ => [$"{path}: {message}"],
    };

    private static IEnumerable<string> Contradictions(Profile profile, string id)
    {
        if (profile.Id != id)
        {
            yield return $"$.id is {profile.Id}, but the file is named {id}.json. They must match.";
        }

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(profile.TimeZone, out _))
        {
            yield return $"$.timeZone is {profile.TimeZone}, which is not a time zone. Use a name such as America/Toronto.";
        }

        for (var i = 0; i < profile.Categories.Count; i++)
        {
            var category = profile.Categories[i];
            var earlier = profile.Categories.Take(i).ToList();
            if (earlier.Any(c => c.Id == category.Id))
            {
                yield return $"$.categories[{i}].id is {category.Id}, which another category has.";
            }

            if (earlier.Any(c => c.Name.Equals(category.Name, StringComparison.OrdinalIgnoreCase)))
            {
                yield return $"$.categories[{i}].name is {category.Name}, which another category has.";
            }
        }

        for (var i = 0; i < profile.SeedQueries.Count; i++)
        {
            if (profile.Categories.All(c => c.Id != profile.SeedQueries[i].Category))
            {
                yield return $"$.seedQueries[{i}].category is {profile.SeedQueries[i].Category}, which is not the ID of a category.";
            }
        }
    }

    /// <summary>Turns the pointer /categories/3/name into the path $.categories[3].name.</summary>
    private static string JsonPath(string pointer) => string.Concat(pointer.Split('/').Skip(1)
        .Select(part => part.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal))
        .Select(part => part.All(char.IsAsciiDigit) ? $"[{part}]" : $".{part}")
        .Prepend("$"));

    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex Quoted();
}
