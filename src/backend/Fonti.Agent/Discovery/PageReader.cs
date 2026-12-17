using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml;
using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Agent.Discovery;

/// <summary>Turns a response into text. No script in it is run, and nothing it refers to is loaded (L2-028).</summary>
public static class PageReader
{
    /// <summary>About 15,000 tokens: enough to see what a source holds without paying for all of it.</summary>
    public const int LongestText = 60_000;

    private static readonly JsonSerializerOptions Readable = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly string[] Unread = ["SCRIPT", "STYLE", "TEMPLATE", "SVG", "HEAD"];

    private static readonly string[] Lines =
        ["P", "DIV", "LI", "TR", "H1", "H2", "H3", "H4", "H5", "H6", "BR", "SECTION", "ARTICLE", "DT", "DD", "UL", "OL", "TABLE"];

    public static async Task<Page> ReadAsync(FetchResult result, CancellationToken cancellationToken)
    {
        var contentType = result.Headers.GetValueOrDefault("Content-Type");
        var media = MediaTypeHeaderValue.TryParse(contentType, out var parsed) ? parsed.MediaType!.ToLowerInvariant() : string.Empty;
        var start = await StartAsync(result.Body, cancellationToken);
        var isMarkup = start.StartsWith('<');
        var isHtml = media is "text/html" or "application/xhtml+xml";

        // Feeds are often sent as text/html, so what is in the file counts for more than its label.
        if (isMarkup && ReadXml(result.Body, isLabelledXml: !isHtml && media.EndsWith("xml", StringComparison.Ordinal)) is { } xml)
        {
            return Cut(result.Url, xml.Type, xml.Text);
        }

        if (isMarkup || isHtml)
        {
            return Cut(result.Url, SourceType.Html, await ReadHtmlAsync(result, contentType, cancellationToken));
        }

        if (start.StartsWith('{') || start.StartsWith('['))
        {
            if (await ReadJsonAsync(result.Body, cancellationToken) is { } json)
            {
                return Cut(result.Url, SourceType.JsonApi, json);
            }
        }

        var isCsv = media == "text/csv" || result.Url.AbsolutePath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
        var text = await ReadTextAsync(result.Body, parsed?.CharSet, cancellationToken);
        return Cut(result.Url, isCsv ? SourceType.Csv : SourceType.Download, text);
    }

    private static Page Cut(Uri url, SourceType type, string text) =>
        text.Length > LongestText ? new Page(url, type, text[..LongestText], true) : new Page(url, type, text, false);

    private static async Task<string> StartAsync(Stream body, CancellationToken cancellationToken)
    {
        body.Position = 0;
        using var reader = new StreamReader(body, leaveOpen: true);
        var buffer = new char[512];
        var read = await reader.ReadBlockAsync(buffer, cancellationToken);
        return new string(buffer, 0, read).TrimStart();
    }

    /// <summary>A feed, a sitemap or other XML, or null if it is a web page or not well formed.</summary>
    private static (SourceType Type, string Text)? ReadXml(Stream body, bool isLabelledXml)
    {
        body.Position = 0;
        var text = new StringBuilder();
        SourceType? type = null;
        try
        {
            using var reader = XmlReader.Create(body, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, CloseInput = false, IgnoreComments = true, IgnoreWhitespace = true,
            });
            while (text.Length <= LongestText && reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        type ??= reader.LocalName switch
                        {
                            "rss" or "RDF" => SourceType.Rss,
                            "feed" => SourceType.Atom,
                            "urlset" or "sitemapindex" => SourceType.Sitemap,
                            "html" => null,
                            _ => isLabelledXml ? SourceType.Download : null,
                        };
                        if (type is null)
                        {
                            return null;
                        }

                        text.Append('<').Append(reader.Name);
                        while (reader.MoveToNextAttribute())
                        {
                            text.Append(' ').Append(reader.Name).Append("=\"").Append(reader.Value).Append('"');
                        }

                        text.Append('>');
                        break;
                    case XmlNodeType.Text or XmlNodeType.CDATA:
                        text.Append(reader.Value);
                        break;
                    case XmlNodeType.EndElement:
                        text.Append("</").Append(reader.Name).AppendLine(">");
                        break;
                }
            }
        }
        catch (XmlException)
        {
            // A feed that breaks off half way still shows what it is. Anything else is read as a web page.
            return type is SourceType.Rss or SourceType.Atom or SourceType.Sitemap ? (type.Value, text.ToString()) : null;
        }

        return type is { } found ? (found, text.ToString()) : null;
    }

    private static async Task<string?> ReadJsonAsync(Stream body, CancellationToken cancellationToken)
    {
        body.Position = 0;
        try
        {
            using var document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
            return JsonSerializer.Serialize(document.RootElement, Readable);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task<string> ReadTextAsync(Stream body, string? charset, CancellationToken cancellationToken)
    {
        body.Position = 0;
        using var reader = new StreamReader(body, EncodingNamed(charset), leaveOpen: true);
        var buffer = new char[LongestText + 1];
        var read = await reader.ReadBlockAsync(buffer, cancellationToken);
        var text = new string(buffer, 0, read);
        return text.Contains('\0') || text.Count(c => c == '\uFFFD') > read / 100 ? string.Empty : text;
    }

    private static Encoding EncodingNamed(string? charset)
    {
        try
        {
            return charset is null ? Encoding.UTF8 : Encoding.GetEncoding(charset.Trim('"'));
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8;
        }
    }

    /// <summary>The page's title, the feeds it names, its structured data and then its text, with the address of each link.</summary>
    private static async Task<string> ReadHtmlAsync(FetchResult result, string? contentType, CancellationToken cancellationToken)
    {
        result.Body.Position = 0;
        using var context = BrowsingContext.New(Configuration.Default);
        using var document = await context.OpenAsync(
            response => response.Content(result.Body).Address(result.Url).Header("Content-Type", contentType ?? "text/html"), cancellationToken);
        var text = new StringBuilder().AppendLine(document.Title);
        foreach (var feed in document.QuerySelectorAll<IHtmlLinkElement>("link[rel~=alternate][type][href]"))
        {
            text.AppendLine($"Feed: {feed.Title} [{feed.Type} {feed.Href}]");
        }

        foreach (var data in document.QuerySelectorAll("script[type='application/ld+json']"))
        {
            // Half at most, so that structured data never hides the page itself.
            var room = (LongestText / 2) - text.Length;
            text.AppendLine(room <= 0 ? string.Empty : data.TextContent.Length > room ? data.TextContent[..room] : data.TextContent);
        }

        if (document.Body is { } body)
        {
            Append(body, text);
        }

        return text.ToString();
    }

    private static void Append(INode node, StringBuilder text)
    {
        // Pages can nest more deeply than the stack allows, so the way back is kept here.
        var ahead = new Stack<(INode? Node, string? Text)>();
        ahead.Push((node, null));
        while (text.Length <= LongestText && ahead.TryPop(out var next))
        {
            if (next.Node is null)
            {
                text.Append(next.Text);
                continue;
            }

            if (next.Node is IText words)
            {
                var plain = string.Join(' ', words.Data.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                if (plain.Length > 0)
                {
                    text.Append(plain).Append(' ');
                }

                continue;
            }

            if (next.Node is not IElement element || Unread.Contains(element.NodeName, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var after = element switch
            {
                IHtmlAnchorElement { Href.Length: > 0 } link => $"[{link.Href}] ",
                IHtmlTimeElement { DateTime.Length: > 0 } time => $"[{time.DateTime}] ",
                _ when Lines.Contains(element.NodeName, StringComparer.OrdinalIgnoreCase) => "\n",
                _ => null,
            };
            if (after is not null)
            {
                ahead.Push((null, after));
            }

            foreach (var child in element.ChildNodes.Reverse())
            {
                ahead.Push((child, null));
            }
        }
    }
}
