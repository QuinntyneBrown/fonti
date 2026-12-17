using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Xml;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Adapters.BuiltIn;

/// <summary>
/// Reads a sitemap, or a sitemap index and the sitemaps it lists (L2-012). Each page is an item
/// keyed by its address. Compressed sitemaps are read too, up to the 50 MB the sitemap protocol allows.
/// </summary>
public sealed class SitemapAdapter : IAdapter
{
    private const int MostSitemaps = 1000;

    private static readonly XmlReaderSettings Safe = new()
    {
        // L2-030: no DTD is read and nothing a sitemap refers to is loaded.
        DtdProcessing = DtdProcessing.Ignore,
        XmlResolver = null,
        IgnoreComments = true,
        MaxCharactersInDocument = 50L * 1024 * 1024,
    };

    public AdapterInfo Describe() => new("sitemap", "1.0.0", [SourceType.Sitemap], []);

    public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Queue<Uri> sitemaps = new([context.Url]);
        HashSet<string> seen = [context.Url.AbsoluteUri];
        while (sitemaps.TryDequeue(out var url))
        {
            await using var result = await context.Http.FetchAsync(new FetchRequest(url), cancellationToken);
            if (result.NotModified)
            {
                continue;
            }

            foreach (var (index, location, modified) in Read(Unpacked(result.Body)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (MappedItem.Link(location, result.Url) is not { } link)
                {
                    continue;
                }

                if (!index)
                {
                    yield return new SourceItem(link.AbsoluteUri) { Url = link, Published = FeedItems.Time(modified) };
                }
                else if (seen.Count < MostSitemaps && seen.Add(link.AbsoluteUri))
                {
                    sitemaps.Enqueue(link);
                }
            }
        }
    }

    /// <summary>Each url or sitemap entry: whether it names another sitemap, its address and when it last changed.</summary>
    private static IEnumerable<(bool Index, string? Location, string? Modified)> Read(Stream body)
    {
        using var reader = XmlReader.Create(body, Safe);
        var root = Xml(() => reader.MoveToContent() == XmlNodeType.Element ? reader.LocalName : null);
        var (index, entry) = root switch
        {
            "urlset" => (false, "url"),
            "sitemapindex" => (true, "sitemap"),
            _ => throw new AdapterException("This is not a sitemap."),
        };
        while (Xml(() => reader.ReadToFollowing(entry, reader.NamespaceURI)))
        {
            var (location, modified) = Xml(() =>
            {
                string? loc = null, lastmod = null;
                using var fields = reader.ReadSubtree();
                fields.Read();
                fields.Read();
                while (!fields.EOF)
                {
                    if (fields.NodeType == XmlNodeType.Element && fields.LocalName is "loc" or "lastmod")
                    {
                        var name = fields.LocalName;
                        var value = fields.ReadElementContentAsString();
                        (loc, lastmod) = name == "loc" ? (value, lastmod) : (loc, value);
                    }
                    else
                    {
                        fields.Read();
                    }
                }

                return (loc, lastmod);
            });
            yield return (index, location, modified);
        }
    }

    /// <summary>The sitemap's text, unpacked if it is gzip-compressed.</summary>
    private static Stream Unpacked(Stream body)
    {
        var start = body.Position;
        var compressed = body.ReadByte() == 0x1F && body.ReadByte() == 0x8B;
        body.Position = start;
        return compressed ? new GZipStream(body, CompressionMode.Decompress, leaveOpen: true) : body;
    }

    private static T Xml<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (XmlException failure)
        {
            throw new AdapterException($"The sitemap is not well-formed XML: {failure.Message}", failure);
        }
        catch (InvalidDataException failure)
        {
            throw new AdapterException($"The sitemap could not be unpacked: {failure.Message}", failure);
        }
    }
}
