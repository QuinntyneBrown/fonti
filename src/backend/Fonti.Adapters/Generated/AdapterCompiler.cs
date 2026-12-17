using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using AngleSharp.Html.Parser;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Fonti.Adapters.Generated;

/// <summary>
/// Compiles a generated adapter in memory, checks every call it makes (L2-030) and loads it only if
/// it passes. Code that passed is kept loaded, so the same code is built once.
/// </summary>
public sealed class AdapterCompiler
{
    private const int MostErrors = 10;

    /// <summary>The namespaces every generated adapter may use without naming them.</summary>
    private static readonly SyntaxTree Usings = CSharpSyntaxTree.ParseText("""
        global using System;
        global using System.Collections.Generic;
        global using System.Linq;
        global using System.Threading;
        global using System.Threading.Tasks;
        """, Options);

    private static readonly Lazy<IReadOnlyList<MetadataReference>> References = new(() =>
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var framework = Directory.GetFiles(runtime, "*.dll").Where(IsManaged);
        var ours = new[] { typeof(IAdapter), typeof(AdapterInfo), typeof(SourceItem), typeof(HtmlParser) }.Select(t => t.Assembly.Location);
        return [.. framework.Concat(ours).Distinct().Select(path => MetadataReference.CreateFromFile(path))];
    });

    private readonly ConcurrentDictionary<string, BuiltAdapter> built = new();

    private static CSharpParseOptions Options => new(LanguageVersion.Latest);

    public BuiltAdapter Build(string code)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
        if (built.TryGetValue(hash, out var known))
        {
            return known;
        }

        var result = Compile(code);
        return result.Reader is null ? result : built.GetOrAdd(hash, result);
    }

    private static BuiltAdapter Compile(string code)
    {
        var tree = CSharpSyntaxTree.ParseText(code, Options);
        if (AdapterSafetyCheck.Forbidden(tree) is { Count: > 0 } forbidden)
        {
            return new BuiltAdapter(forbidden, null);
        }

        var compilation = CSharpCompilation.Create(
            "Fonti.Generated." + Guid.NewGuid().ToString("N"),
            [tree, Usings],
            References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: false));
        var errors = compilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Take(MostErrors)
            .Select(d => $"Line {d.Location.GetLineSpan().StartLinePosition.Line + 1}: {d.GetMessage(CultureInfo.InvariantCulture)}")
            .ToList();
        if (errors.Count > 0)
        {
            return new BuiltAdapter(errors, null);
        }

        if (AdapterSafetyCheck.Problems(compilation.GetSemanticModel(tree)) is { Count: > 0 } problems)
        {
            return new BuiltAdapter(problems, null);
        }

        using var assembly = new MemoryStream();
        var emitted = compilation.Emit(assembly);
        if (!emitted.Success)
        {
            return new BuiltAdapter([.. emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(MostErrors).Select(d => d.ToString())], null);
        }

        assembly.Position = 0;
        var loaded = new AssemblyLoadContext(compilation.AssemblyName, isCollectible: true).LoadFromStream(assembly);
        var types = loaded.GetTypes().Where(t => typeof(IAdapter).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false } && t.GetConstructor(Type.EmptyTypes) is not null).ToList();
        return types.Count == 1
            ? new BuiltAdapter([], new Reader((IAdapter)Activator.CreateInstance(types[0])!))
            : new BuiltAdapter(["The code must have one class that implements IAdapter, with a constructor that takes nothing."], null);
    }

    private static bool IsManaged(string path)
    {
        try
        {
            System.Reflection.AssemblyName.GetAssemblyName(path);
            return true;
        }
        catch (BadImageFormatException)
        {
            return false;
        }
    }

    private sealed class Reader(IAdapter adapter) : IAdapterReader
    {
        public IAsyncEnumerable<SourceItem> ReadAsync(Source source, AdapterProgress? cursor, IPoliteHttpClient http, CancellationToken cancellationToken) =>
            AdapterSet.Read(adapter, source, cursor, http, cancellationToken);
    }
}
