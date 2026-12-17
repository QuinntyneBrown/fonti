using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Adapters.BuiltIn;

/// <summary>
/// Reads a JSON API through the source's mapping (L2-012): <c>items</c> is the path to the list,
/// <c>key</c> the field that identifies an item, and <c>next</c> or <c>page-param</c> how to reach
/// the next page. Paths are field names joined by dots, with <c>$</c> for the whole response.
/// </summary>
public sealed class JsonApiAdapter : IAdapter
{
    /// <summary>A source with more pages than this is refused rather than read without end.</summary>
    private const int MostPages = 1000;

    private static readonly JsonDocumentOptions Options = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    public AdapterInfo Describe() =>
        new("json-api", "1.0.0", [SourceType.JsonApi], ["items", "key"], ["next", "next-param", "page-param", .. MappedItem.Fields]);

    public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var mapping = context.Config;
        string? Setting(string name) => mapping.TryGetValue(name, out var value) ? MappedItem.Text(value) : null;
        var (itemsPath, keyPath) = (Setting("items")!, Setting("key")!);

        HashSet<string> read = [];
        var item = 0;
        var readable = 0;
        for (var (url, page) = (context.Url, 1); url is not null && read.Add(url.AbsoluteUri); page++)
        {
            if (page > MostPages)
            {
                throw new AdapterException($"The source has more than {MostPages} pages. Check how the mapping reaches the next page.");
            }

            await using var result = await context.Http.FetchAsync(new FetchRequest(url), cancellationToken);
            if (result.NotModified)
            {
                yield break;
            }

            using var document = await Parse(result.Body, cancellationToken);
            var list = Find(document.RootElement, itemsPath) is { ValueKind: JsonValueKind.Array } found
                ? found
                : throw new AdapterException($"There is no list at {itemsPath}.");
            foreach (var element in list.EnumerateArray())
            {
                item++;
                if (Text(Find(element, keyPath)) is not { } key)
                {
                    context.CouldNotRead($"Item {item} has no {keyPath}.");
                    continue;
                }

                readable++;
                yield return MappedItem.Build(key, field => Setting(field) is { } path ? Text(Find(element, path)) : null, result.Url);
            }

            url = Setting("next") is { } next
                ? Text(Find(document.RootElement, next)) is { } value
                    ? Setting("next-param") is { } parameter ? MappedItem.WithQuery(context.Url, parameter, value) : MappedItem.Link(value, result.Url)
                    : null
                : Setting("page-param") is { } pageParameter && list.GetArrayLength() > 0
                    ? MappedItem.WithQuery(context.Url, pageParameter, (page + 1).ToString(CultureInfo.InvariantCulture))
                    : null;
        }

        context.Finish(readable);
    }

    private static async Task<JsonDocument> Parse(Stream body, CancellationToken cancellationToken)
    {
        try
        {
            return await JsonDocument.ParseAsync(body, Options, cancellationToken);
        }
        catch (JsonException failure)
        {
            throw new AdapterException($"The response is not valid JSON: {failure.Message}", failure);
        }
    }

    /// <summary>The value at a path of field names and list positions joined by dots, or null.</summary>
    private static JsonElement? Find(JsonElement element, string path)
    {
        foreach (var step in path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (step == "$")
            {
                continue;
            }

            if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(step, out var child))
            {
                element = child;
            }
            else if (element.ValueKind == JsonValueKind.Array && int.TryParse(step, CultureInfo.InvariantCulture, out var index)
                && index >= 0 && index < element.GetArrayLength())
            {
                element = element[index];
            }
            else
            {
                return null;
            }
        }

        return element;
    }

    /// <summary>A text, number or true or false as text. Lists and objects are not a field's value.</summary>
    private static string? Text(JsonElement? value) => value?.ValueKind switch
    {
        JsonValueKind.String => MappedItem.Text(value.Value.GetString()),
        JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.Value.GetRawText(),
        _ => null,
    };
}
