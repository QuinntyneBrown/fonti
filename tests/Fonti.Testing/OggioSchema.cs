using System.Text.Json.Nodes;
using Json.Schema;

namespace Fonti.Testing;

/// <summary>Fonti's copy of Oggio's event import format, and Oggio's own template, from docs/schema.</summary>
public static class OggioSchema
{
    private static readonly string SchemaFolder = FindFolder();

    private static readonly Lazy<JsonSchema> Schema = new(() => JsonSchema.FromText(File.ReadAllText(Path.Combine(SchemaFolder, "oggio-events.schema.json"))));

    public static string Folder => SchemaFolder;

    public static string Template => File.ReadAllText(Path.Combine(Folder, "oggio-events-template.json"));

    /// <summary>Each problem with its JSON path, or none.</summary>
    public static IReadOnlyList<string> Problems(string json)
    {
        var result = Schema.Value.Evaluate(JsonNode.Parse(json), new EvaluationOptions { OutputFormat = OutputFormat.List });
        return result.IsValid
            ? []
            : [.. (result.Details ?? []).Where(d => d.Errors is { Count: > 0 }).SelectMany(d => d.Errors!.Select(e => $"{d.InstanceLocation}: {e.Value}"))];
    }

    private static string FindFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var schema = Path.Combine(folder.FullName, "docs", "schema");
            if (File.Exists(Path.Combine(schema, "oggio-events.schema.json")))
            {
                return schema;
            }
        }

        throw new DirectoryNotFoundException("docs/schema was not found above the test's folder.");
    }
}
