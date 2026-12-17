using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Fonti.Adapters.Generated;

/// <summary>
/// What generated code may use (L2-030). It is a list of what is allowed, not of what is not: text,
/// collections, LINQ, regular expressions, JSON, LINQ to XML read through <see cref="AdapterXml"/>,
/// AngleSharp's HTML parser and the adapter contract. Nothing in it starts a process, touches a file or reaches the network, so the
/// provided client is the only way out.
/// </summary>
internal static class AdapterSafetyCheck
{
    private static readonly HashSet<string> Namespaces =
    [
        "System.Collections", "System.Collections.Generic", "System.Collections.ObjectModel", "System.Linq", "System.Text",
        "System.Text.RegularExpressions", "System.Text.Json", "System.Text.Json.Nodes", "System.Globalization", "System.Threading.Tasks",
        "System.Xml.Linq", "AngleSharp.Dom", "AngleSharp.Html.Dom", "AngleSharp.Html.Parser",
    ];

    private static readonly HashSet<string> Types =
    [
        "System.Object", "System.String", "System.Char", "System.Boolean", "System.Byte", "System.SByte", "System.Int16", "System.UInt16",
        "System.Int32", "System.UInt32", "System.Int64", "System.UInt64", "System.Single", "System.Double", "System.Decimal", "System.Void",
        "System.Math", "System.MathF", "System.Convert", "System.Enum", "System.Array", "System.Nullable", "System.Index", "System.Range",
        "System.Span", "System.ReadOnlySpan", "System.Memory", "System.ReadOnlyMemory", "System.MemoryExtensions", "System.HashCode", "System.Guid",
        "System.DateTime", "System.DateTimeOffset", "System.DateOnly", "System.TimeOnly", "System.TimeSpan", "System.DayOfWeek", "System.DateTimeKind",
        "System.Uri", "System.UriKind", "System.UriPartial", "System.UriComponents", "System.UriFormat", "System.MidpointRounding",
        "System.StringComparison", "System.StringComparer", "System.StringSplitOptions", "System.FormattableString", "System.IFormatProvider",
        "System.IDisposable", "System.IAsyncDisposable", "System.IEquatable", "System.IComparable", "System.Lazy", "System.Version",
        "System.Func", "System.Action", "System.Predicate", "System.Comparison", "System.Converter", "System.Tuple", "System.ValueTuple",
        "System.Exception", "System.ArgumentException", "System.ArgumentNullException", "System.ArgumentOutOfRangeException",
        "System.FormatException", "System.InvalidOperationException", "System.NotSupportedException", "System.OverflowException",
        "System.Threading.CancellationToken", "System.Runtime.CompilerServices.EnumeratorCancellationAttribute", "System.Net.WebUtility",
        "System.IO.Stream", "System.IO.StreamReader", "System.IO.TextReader", "System.IO.StringReader", "System.IO.MemoryStream", "System.IO.SeekOrigin",
        "Fonti.Adapters.IAdapter", "Fonti.Adapters.AdapterContext", "Fonti.Adapters.AdapterXml", "Fonti.Application.Adapters.AdapterInfo", "Fonti.Application.Adapters.AdapterException",
        "Fonti.Application.Fetching.IPoliteHttpClient", "Fonti.Application.Fetching.FetchRequest", "Fonti.Application.Fetching.FetchResult",
        "Fonti.Application.Fetching.FetchException", "Fonti.Domain.Sources.SourceItem", "Fonti.Domain.Sources.SourceType",
    ];

    /// <summary>Members of allowed types that read or write files, load other code or leave the parsed page.</summary>
    private static readonly HashSet<string> Members =
    [
        "Load", "LoadAsync", "Save", "SaveAsync", "WriteTo", "WriteToAsync", "CreateWriter", "GetType", "Context", "DefaultView",
        "Submit", "SubmitAsync", "Navigate", "NavigateAsync", "XDocument.Parse", "XElement.Parse", "XNode.ReadFrom",
    ];

    /// <summary>What the code may not have at all, found before it is compiled.</summary>
    public static List<string> Forbidden(SyntaxTree tree) =>
    [
        .. tree.GetRoot().DescendantTokens()
            .Where(t => t.Kind() is SyntaxKind.UnsafeKeyword or SyntaxKind.ExternKeyword or SyntaxKind.FixedKeyword
                or SyntaxKind.ArgListKeyword or SyntaxKind.MakeRefKeyword or SyntaxKind.RefTypeKeyword or SyntaxKind.RefValueKeyword)
            .Select(t => Problem(t.GetLocation(), t.Text))
            .Distinct(),
    ];

    /// <summary>Every name the code uses that is not allowed, each once, with the line it is first on.</summary>
    public static List<string> Problems(SemanticModel model)
    {
        Dictionary<string, Location> found = [];
        foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes())
        {
            foreach (var refused in new[] { Refused(model.GetSymbolInfo(node).Symbol), Refused(model.GetTypeInfo(node).Type) })
            {
                if (refused is not null)
                {
                    found.TryAdd(refused, node.GetLocation());
                }
            }
        }

        return [.. found.Select(f => Problem(f.Value, f.Key))];
    }

    private static string Problem(Location location, string what) =>
        $"Line {location.GetLineSpan().StartLinePosition.Line + 1}: {what} is not allowed in an adapter.";

    private static string? Refused(ISymbol? symbol) => symbol switch
    {
        null or INamespaceSymbol or ILabelSymbol or IDiscardSymbol => null,
        ILocalSymbol local => Refused(local.Type),
        IParameterSymbol parameter => Refused(parameter.Type),
        IRangeVariableSymbol => null,
        ITypeSymbol type => RefusedType(type),
        _ when IsOwn(symbol) => null,
        IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
            when constructor.ContainingType.ToDisplayString() == "System.IO.StreamReader" && constructor.Parameters.FirstOrDefault()?.Type.SpecialType == SpecialType.System_String
            => "a StreamReader that opens a file",
        _ when Members.Contains(symbol.Name) || Members.Contains($"{symbol.ContainingType?.Name}.{symbol.Name}") => $"{symbol.ContainingType?.Name}.{symbol.Name}",
        IMethodSymbol { ReducedFrom: { } extension } => RefusedType(extension.ContainingType),
        _ => symbol.ContainingType is { } owner ? RefusedType(owner) : null,
    };

    private static string? RefusedType(ITypeSymbol type)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                return RefusedType(array.ElementType);
            case IPointerTypeSymbol or IFunctionPointerTypeSymbol:
                return "a pointer";
            case IDynamicTypeSymbol:
                return "dynamic";
            case ITypeParameterSymbol or IErrorTypeSymbol:
                return null;
            case INamedTypeSymbol named:
                if (named.TypeArguments.Select(RefusedType).FirstOrDefault(r => r is not null) is { } argument)
                {
                    return argument;
                }

                if (IsOwn(named) || named.IsAnonymousType)
                {
                    return null;
                }

                var definition = named.OriginalDefinition;
                if (definition.ContainingType is { } outer)
                {
                    return RefusedType(outer);
                }

                var space = definition.ContainingNamespace.ToDisplayString();
                var name = $"{space}.{definition.Name}";
                return Namespaces.Contains(space) || Types.Contains(name) ? null : name;
            default:
                return type.ToDisplayString();
        }
    }

    /// <summary>Declared in the generated code itself, which is checked as a whole.</summary>
    private static bool IsOwn(ISymbol symbol) => symbol.Locations.Any(l => l.IsInSource);
}
