using System.Runtime.CompilerServices;
using System.Text;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Adapters.BuiltIn;

/// <summary>
/// Reads a CSV file with a header row (L2-012). <c>key</c> names the column that identifies a row.
/// Each other field is read from the column the mapping names, or else from the column with the
/// field's own name. The separator is a comma, semicolon or tab, whichever the header uses most,
/// unless <c>delimiter</c> names it.
/// </summary>
public sealed class CsvAdapter : IAdapter
{
    public AdapterInfo Describe() => new("csv", "1.0.0", [SourceType.Csv], ["key"], ["delimiter", .. MappedItem.Fields]);

    public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var result = await context.Http.FetchAsync(new FetchRequest(context.Url), cancellationToken);
        if (result.NotModified)
        {
            yield break;
        }

        string text;
        using (var reader = new StreamReader(result.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
        {
            text = await reader.ReadToEndAsync(cancellationToken);
        }

        var delimiter = Delimiter(context.Config.GetValueOrDefault("delimiter"), text);
        using var rows = Rows(text, delimiter).GetEnumerator();
        if (!rows.MoveNext())
        {
            yield break;
        }

        var header = rows.Current.Fields.Select(f => f.Trim()).ToList();
        int Column(string name) => header.FindIndex(h => string.Equals(h, name, StringComparison.OrdinalIgnoreCase)) is >= 0 and var at
            ? at
            : throw new AdapterException($"The CSV has no column named {name}. Its columns are: {string.Join(", ", header)}.");
        var keyName = context.Config["key"].Trim();
        var key = Column(keyName);
        var columns = MappedItem.Fields.ToDictionary(
            field => field,
            field => context.Config.TryGetValue(field, out var named) && MappedItem.Text(named) is { } name
                ? Column(name)
                : header.FindIndex(h => string.Equals(h, field, StringComparison.OrdinalIgnoreCase)));
        var read = 0;

        while (rows.MoveNext())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (line, fields) = rows.Current;
            if (fields.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            string? Cell(int at) => at >= 0 && at < fields.Count ? MappedItem.Text(fields[at]) : null;
            if (Cell(key) is not { } itemKey)
            {
                context.CouldNotRead($"Row {line} has no {keyName}.");
                continue;
            }

            read++;
            yield return MappedItem.Build(itemKey, field => Cell(columns[field]), result.Url);
        }

        context.Finish(read);
    }

    private static char Delimiter(string? named, string text)
    {
        if (MappedItem.Text(named) is { } given)
        {
            return given.Equals("tab", StringComparison.OrdinalIgnoreCase) || given == "\\t" ? '\t' : given[0];
        }

        var header = text[..(text.IndexOfAny(['\r', '\n']) is >= 0 and var end ? end : text.Length)];
        return new[] { ',', ';', '\t' }.MaxBy(c => header.Count(h => h == c));
    }

    /// <summary>Each record with the line it starts on. Quoted fields may hold separators, line breaks and doubled quotes.</summary>
    private static IEnumerable<(int Line, List<string> Fields)> Rows(string text, char delimiter)
    {
        var (at, line) = (text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0, 1);
        while (at < text.Length)
        {
            var start = line;
            List<string> fields = [];
            var field = new StringBuilder();
            var quoted = false;
            for (; at < text.Length; at++)
            {
                var c = text[at];
                if (quoted)
                {
                    if (c == '"' && at + 1 < text.Length && text[at + 1] == '"')
                    {
                        field.Append('"');
                        at++;
                    }
                    else if (c == '"')
                    {
                        quoted = false;
                    }
                    else
                    {
                        line += c == '\n' ? 1 : 0;
                        field.Append(c);
                    }
                }
                else if (c == '"' && field.Length == 0)
                {
                    quoted = true;
                }
                else if (c == delimiter)
                {
                    fields.Add(field.ToString());
                    field.Clear();
                }
                else if (c is '\r' or '\n')
                {
                    at += c == '\r' && at + 1 < text.Length && text[at + 1] == '\n' ? 2 : 1;
                    line++;
                    break;
                }
                else
                {
                    field.Append(c);
                }
            }

            if (quoted)
            {
                throw new AdapterException($"Row {start} has a quote that is never closed.");
            }

            fields.Add(field.ToString());
            yield return (start, fields);
        }
    }
}
