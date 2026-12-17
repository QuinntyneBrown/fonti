// Acceptance Test
// Traces to: L2-013, L2-030
// Description: generated adapter code is compiled and checked before it may run. It may not start
// processes, touch files, reach the network except through the provided client, or use reflection,
// and XML it parses keeps DTDs and external entities off.

using Fonti.Adapters.Generated;
using Fonti.Application.Adapters;
using Fonti.Domain.Sources;
using Fonti.Testing;

namespace Fonti.Adapters.Tests.Acceptance;

public sealed class AdapterSafetyCheckTests
{
    private const string Page = "https://library.example/events";

    public const string HtmlAdapter = """
        using System.Runtime.CompilerServices;
        using AngleSharp.Html.Parser;
        using Fonti.Adapters;
        using Fonti.Application.Adapters;
        using Fonti.Application.Fetching;
        using Fonti.Domain.Sources;

        public sealed class LibraryEvents : IAdapter
        {
            public AdapterInfo Describe() => new("generated", "1.0.0", [SourceType.Html], []);

            public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
            {
                await using var page = await context.Http.FetchAsync(new FetchRequest(context.Url), cancellationToken);
                var document = await new HtmlParser().ParseDocumentAsync(page.Body, cancellationToken);
                foreach (var element in document.QuerySelectorAll("li.event"))
                {
                    yield return new SourceItem(element.GetAttribute("id")!)
                    {
                        Title = element.TextContent.Trim(),
                        Url = new Uri(page.Url, element.QuerySelector("a")?.GetAttribute("href") ?? ""),
                    };
                }
            }
        }
        """;

    private readonly FakeSites sites = new();

    [Fact]
    public async Task A_safe_adapter_is_built_and_reads_the_page()
    {
        sites.Has(Page, """<ul><li class="event" id="e1"><a href="/e/1">Baby time</a></li><li class="event" id="e2">Songs</li></ul>""");

        var built = new AdapterCompiler().Build(HtmlAdapter);

        Assert.Empty(built.Problems);
        Assert.Equal(
            [new SourceItem("e1") { Title = "Baby time", Url = new Uri("https://library.example/e/1") }, new SourceItem("e2") { Title = "Songs", Url = new Uri(Page) }],
            await Read(built));
    }

    [Theory]
    [InlineData("""System.Diagnostics.Process.Start("sh");""", "System.Diagnostics.Process")]
    [InlineData("""System.IO.File.WriteAllText("/tmp/x", "x");""", "System.IO.File")]
    [InlineData("""using var reader = new System.IO.StreamReader("/etc/passwd");""", "a StreamReader that opens a file")]
    [InlineData("""new System.Net.Http.HttpClient().GetStringAsync("https://elsewhere.example");""", "System.Net.Http.HttpClient")]
    [InlineData("""System.Net.Sockets.Socket.OSSupportsIPv4.ToString();""", "System.Net.Sockets.Socket")]
    [InlineData("""System.Environment.Exit(1);""", "System.Environment")]
    [InlineData("""var file = System.Type.GetType("System.IO.File");""", "System.Type")]
    [InlineData("""var type = "x".GetType();""", "GetType")]
    [InlineData("""System.Reflection.Assembly.Load("Other");""", "System.Reflection.Assembly")]
    [InlineData("""System.Threading.Thread.Sleep(1);""", "System.Threading.Thread")]
    [InlineData("""var lambda = System.Linq.Expressions.Expression.Constant(1);""", "System.Linq.Expressions")]
    [InlineData("""System.Xml.Linq.XDocument.Load("/etc/passwd");""", "XDocument.Load")]
    [InlineData("""var reader = System.Xml.XmlReader.Create(new System.IO.MemoryStream());""", "System.Xml.XmlReader")]
    [InlineData("""var xml = System.Xml.Linq.XDocument.Parse("<a/>");""", "XDocument.Parse")]
    [InlineData("""dynamic anything = 1;""", "dynamic")]
    [InlineData("""unsafe { int value = 1; int* pointer = &value; }""", "unsafe")]
    public void Code_that_could_escape_its_folder_or_the_client_is_refused(string statement, string named)
    {
        var built = new AdapterCompiler().Build(Bad($"private static void Danger() {{ {statement} }}"));

        Assert.Null(built.Reader);
        Assert.Contains(built.Problems, p => p.Contains(named, StringComparison.Ordinal) && p.StartsWith("Line ", StringComparison.Ordinal));
    }

    [Fact]
    public void A_native_call_is_refused() =>
        Assert.Contains(
            new AdapterCompiler().Build(Bad("""[System.Runtime.InteropServices.DllImport("libc")] private static extern int system(string command);""")).Problems,
            p => p.Contains("extern", StringComparison.Ordinal));

    [Fact]
    public void Code_that_does_not_compile_is_refused_with_its_errors() =>
        Assert.StartsWith("Line 1: ", Assert.Single(new AdapterCompiler().Build("this is not C#").Problems.Take(1)));

    [Fact]
    public void Code_without_an_adapter_is_refused() =>
        Assert.Equal(
            ["The code must have one class that implements IAdapter, with a constructor that takes nothing."],
            new AdapterCompiler().Build("public sealed class Nothing { }").Problems);

    [Fact]
    public async Task XML_with_an_external_entity_is_not_resolved()
    {
        sites.Has(Page, """<!DOCTYPE e [<!ENTITY x SYSTEM "file:///etc/passwd">]><events><event id="&x;" /></events>""", "application/xml");
        var built = new AdapterCompiler().Build("""
            using System.Runtime.CompilerServices;
            using System.Xml.Linq;
            using Fonti.Adapters;
            using Fonti.Application.Adapters;
            using Fonti.Application.Fetching;
            using Fonti.Domain.Sources;

            public sealed class XmlEvents : IAdapter
            {
                public AdapterInfo Describe() => new("generated", "1.0.0", [SourceType.Html], []);

                public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
                {
                    await using var page = await context.Http.FetchAsync(new FetchRequest(context.Url), cancellationToken);
                    foreach (var e in AdapterXml.Parse(page.Body).Descendants("event"))
                    {
                        yield return new SourceItem((string)e.Attribute("id")!);
                    }
                }
            }
            """);
        Assert.Empty(built.Problems);

        var failure = await Assert.ThrowsAnyAsync<Exception>(() => Read(built));

        Assert.Contains("DTD", failure.Message, StringComparison.Ordinal);
    }

    private async Task<List<SourceItem>> Read(BuiltAdapter built) =>
        await built.Reader!.ReadAsync(new Source("Library", new Uri(Page), SourceType.Html), null, sites, default).ToListAsync();

    private static string Bad(string member) => $$"""
        using System.Runtime.CompilerServices;
        using Fonti.Adapters;
        using Fonti.Application.Adapters;
        using Fonti.Domain.Sources;

        public sealed class Bad : IAdapter
        {
            public AdapterInfo Describe() => new("generated", "1.0.0", [SourceType.Html], []);

            public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
            {
                await Task.CompletedTask;
                yield break;
            }

            {{member}}
        }
        """;
}
