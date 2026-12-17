using Fonti.Application.Sources;
using Fonti.Domain.Sources;

namespace Fonti.Application.Adapters;

/// <summary>Sets fields of a source's mapping, each written as name=value. An empty value removes the field.</summary>
public sealed record MapSource(string Id, IReadOnlyList<string> Fields);

/// <summary>Tells a source's adapter what it needs to know about the source (L2-012).</summary>
public sealed class MapSourceHandler(ISourceStore sources, IAdapters adapters)
{
    public async Task<Source> HandleAsync(MapSource command, CancellationToken cancellationToken)
    {
        Dictionary<string, string> fields = [];
        foreach (var field in command.Fields)
        {
            var equals = field.IndexOf('=', StringComparison.Ordinal);
            if (equals < 1)
            {
                throw new InvalidInputException("Write each field as name=value, such as items=data.events.");
            }

            fields[field[..equals].Trim()] = field[(equals + 1)..];
        }

        var source = await sources.FindAsync(command.Id, cancellationToken) ?? throw new SourceNotFoundException();
        var adapter = adapters.For(source) ?? throw new InvalidInputException("No adapter fits this source yet.");
        if (fields.Keys.FirstOrDefault(name => !adapter.Fields.Contains(name)) is { } unknown)
        {
            throw new InvalidInputException($"{unknown} is not a field of the {adapter.Id} adapter's mapping. Its fields are: {string.Join(", ", adapter.Fields)}.");
        }

        return await sources.ChangeAsync(source.Id, s => s.Map(fields), cancellationToken) ?? throw new SourceNotFoundException();
    }
}
