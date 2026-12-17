using System.Xml;
using System.Xml.Linq;

namespace Fonti.Adapters;

/// <summary>How generated adapters read XML: with no DTD and nothing loaded from elsewhere (L2-030).</summary>
public static class AdapterXml
{
    private static readonly XmlReaderSettings Safe = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        CloseInput = false,
    };

    /// <exception cref="XmlException">The XML is not well-formed, or has a DTD.</exception>
    public static XDocument Parse(Stream body)
    {
        using var reader = XmlReader.Create(body, Safe);
        return XDocument.Load(reader);
    }

    /// <exception cref="XmlException">The XML is not well-formed, or has a DTD.</exception>
    public static XDocument Parse(string text)
    {
        using var reader = XmlReader.Create(new StringReader(text), Safe);
        return XDocument.Load(reader);
    }
}
