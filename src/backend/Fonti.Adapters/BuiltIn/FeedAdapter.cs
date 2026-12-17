using System.Runtime.CompilerServices;
using System.Xml;
using System.Xml.Linq;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Adapters.BuiltIn;

/// <summary>
/// Reads RSS 2.0, RSS 1.0 and Atom (L2-012). The key is the entry's guid or id. Event times come
/// only from event elements, never from the date an entry was published.
/// </summary>
public sealed class FeedAdapter : IAdapter
{
    private static readonly XmlReaderSettings Safe = new()
    {
        // L2-030: no DTD is read and nothing a feed refers to is loaded.
        DtdProcessing = DtdProcessing.Ignore,
        XmlResolver = null,
        IgnoreComments = true,
        CloseInput = false,
    };

    public AdapterInfo Describe() => new("feed", "1.0.0", [SourceType.Rss, SourceType.Atom], []);

    public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var result = await context.Http.FetchAsync(new FetchRequest(context.Url), cancellationToken);
        if (result.NotModified)
        {
            yield break;
        }

        SkipSpace(result.Body);
        using var reader = XmlReader.Create(result.Body, Safe);
        var entry = Read(() => reader.MoveToContent() == XmlNodeType.Element ? reader.LocalName : null) switch
        {
            "rss" or "RDF" => "item",
            "feed" => "entry",
            _ => throw new AdapterException("This is not an RSS or Atom feed."),
        };
        var read = 0;
        while (Read(() => Next(reader, entry)) is { } element)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (FeedItems.From(element, result.Url) is not { } item)
            {
                context.CouldNotRead($"Entry {read + context.Unreadable + 1} has no guid, id, link or title.");
                continue;
            }

            read++;
            yield return item;
        }

        context.Finish(read);
    }

    /// <summary>The next entry, or null at the end.</summary>
    private static XElement? Next(XmlReader reader, string entry)
    {
        while (!reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == entry)
            {
                return (XElement)XNode.ReadFrom(reader);
            }

            reader.Read();
        }

        return null;
    }

    private static T Read<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (XmlException failure)
        {
            throw new AdapterException($"The feed is not well-formed XML: {failure.Message}", failure);
        }
    }

    /// <summary>Some feeds start with a blank line, which XML does not allow before its declaration. The text is then read as UTF-8.</summary>
    private static void SkipSpace(Stream body)
    {
        var start = body.Position;
        if (body.ReadByte() == 0xEF && body.ReadByte() == 0xBB && body.ReadByte() == 0xBF)
        {
            start += 3;
        }

        body.Position = start;
        while (body.ReadByte() is ' ' or '\t' or '\r' or '\n')
        {
            start++;
        }

        body.Position = start;
    }
}
