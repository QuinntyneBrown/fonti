using System.Globalization;
using System.Text;

namespace Fonti.Application.Sources;

/// <summary>
/// The Sources screen's search (L2-065): every word must appear in the name, address, tags, note or
/// last error, case and accents ignored. "A phrase" must appear as written, field:word searches
/// one field, and -word leaves out the sources that hold it.
/// </summary>
public sealed class SourceSearch
{
    /// <summary>The fields a term can name, and those a plain term looks in.</summary>
    public static readonly IReadOnlyList<string> Fields = ["name", "url", "domain", "tag", "note", "error"];

    private static readonly string[] PlainFields = ["name", "url", "tag", "note", "error"];

    private SourceSearch(IReadOnlyList<Term> terms, bool plain)
    {
        Terms = terms;
        Plain = plain;
    }

    public static SourceSearch None { get; } = new([], false);

    public IReadOnlyList<Term> Terms { get; }

    /// <summary>The search could not be read by its rules, so it was searched as plain words (L2-065).</summary>
    public bool Plain { get; }

    public bool IsEmpty => Terms.Count == 0;

    public static SourceSearch Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return None;
        }

        if (text.Count(c => c == '"') % 2 == 1)
        {
            return new([.. Words(text.Replace("\"", " ", StringComparison.Ordinal)).Select(w => new Term(null, Fold(w), false))], true);
        }

        var terms = new List<Term>();
        var at = 0;
        while (at < text.Length)
        {
            if (char.IsWhiteSpace(text[at]))
            {
                at++;
                continue;
            }

            var not = text[at] == '-' && at + 1 < text.Length && !char.IsWhiteSpace(text[at + 1]);
            if (not)
            {
                at++;
            }

            string? field = null;
            var colon = text.IndexOf(':', at);
            var space = IndexOfSpace(text, at);
            if (colon > at && colon < space && Fields.Contains(text[at..colon].ToLowerInvariant()))
            {
                field = text[at..colon].ToLowerInvariant();
                at = colon + 1;
            }

            string value;
            if (at < text.Length && text[at] == '"')
            {
                var close = text.IndexOf('"', at + 1);
                value = text[(at + 1)..close];
                at = close + 1;
            }
            else
            {
                var end = IndexOfSpace(text, at);
                value = text[at..end];
                at = end;
            }

            if (!string.IsNullOrWhiteSpace(value))
            {
                terms.Add(new Term(field, Fold(value.Trim()), not));
            }
        }

        return new(terms, false);
    }

    /// <summary>Whether the source matches, and the fields other than its name and address that matched.</summary>
    public (bool Matches, IReadOnlyList<string> MatchedIn) Match(Func<string, IEnumerable<string>> valuesOf)
    {
        var folded = new Dictionary<string, List<string>>();
        IReadOnlyList<string> In(string field)
        {
            if (!folded.TryGetValue(field, out var values))
            {
                folded[field] = values = [.. valuesOf(field).Select(Fold)];
            }

            return values;
        }

        var matchedIn = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var term in Terms)
        {
            var fields = term.Field is { } one ? [one] : PlainFields;
            var hits = fields.Where(f => In(f).Any(v => v.Contains(term.Text, StringComparison.Ordinal))).ToList();
            if (term.Not ? hits.Count > 0 : hits.Count == 0)
            {
                return (false, []);
            }

            if (!term.Not && !hits.Contains("name") && !hits.Contains("url"))
            {
                matchedIn.UnionWith(hits);
            }
        }

        return (true, [.. matchedIn]);
    }

    /// <summary>Lower case with accents taken off, so that "Montréal" finds "montreal".</summary>
    public static string Fold(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var kept = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            kept.Append(c);
        }

        return kept.ToString().Normalize(NormalizationForm.FormC);
    }

    private static IEnumerable<string> Words(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static int IndexOfSpace(string text, int from)
    {
        for (var i = from; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                return i;
            }
        }

        return text.Length;
    }

    /// <param name="Field">The one field to search, or null for the name, address, tags, note and error.</param>
    /// <param name="Text">Folded by <see cref="Fold"/>.</param>
    public sealed record Term(string? Field, string Text, bool Not);
}
