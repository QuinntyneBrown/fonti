using Fonti.Domain;
using Fonti.Domain.Tags;

namespace Fonti.Application.Tags;

/// <summary>A typed query could not be read (L2-081).</summary>
/// <param name="position">The number of the character where it stops making sense, counted from 1.</param>
public sealed class QueryException(string message, int position) : InvalidInputException(message)
{
    public int Position { get; } = position;
}

/// <summary>
/// Reads a search by tag that was typed as a query (L2-081), such as
/// <c>tags has all ("Prenatal", "Toronto") and (kind = source or status = failed)</c>.
/// <c>not</c> binds before <c>and</c>, and <c>and</c> before <c>or</c>. Whatever is written is a
/// field, an operator or a value of this language and nothing else: no part of it is ever run.
/// </summary>
public static class TagQuery
{
    public const int Longest = 1000;
    public const int Deepest = 20;
    public const string TooLong = "Keep the query to 1,000 characters or fewer.";
    public const string TooDeep = "Nest groups and NOT at most 20 deep.";

    private const string Operators = "=, != or ~";

    private enum Piece
    {
        Word,
        Quoted,
        Operator,
        Open,
        Close,
        Comma,
    }

    /// <param name="tags">Each tag's number by its lookup name (<see cref="Tag.LookupOf"/>).</param>
    /// <returns>What a record must satisfy. An empty query is satisfied by every record.</returns>
    /// <exception cref="QueryException">The query cannot be read. The first thing wrong is the one named.</exception>
    public static TagCondition Parse(string text, IReadOnlyDictionary<string, int> tags)
    {
        if (text.Length > Longest)
        {
            throw new QueryException(TooLong, Longest + 1);
        }

        var tokens = Tokens(text);
        if (tokens.Count == 0)
        {
            return new AllOf([]);
        }

        var reader = new Reader(tokens, text.TrimEnd().Length, tags);
        var condition = reader.Either(0);
        return reader.Next is { } extra ? throw new QueryException($"Expected AND or OR before “{extra.Text}”", extra.At + 1) : condition;
    }

    private static List<Token> Tokens(string text)
    {
        List<Token> tokens = [];
        var at = 0;
        while (at < text.Length)
        {
            var start = at;
            var c = text[at];
            if (char.IsWhiteSpace(c))
            {
                at++;
            }
            else if (c == '"')
            {
                tokens.Add(new Token(Piece.Quoted, Quoted(text, ref at), start));
            }
            else if (c is '(' or ')' or ',')
            {
                tokens.Add(new Token(c == '(' ? Piece.Open : c == ')' ? Piece.Close : Piece.Comma, c.ToString(), start));
                at++;
            }
            else if (c is '=' or '~')
            {
                tokens.Add(new Token(Piece.Operator, c.ToString(), start));
                at++;
            }
            else if (c == '!')
            {
                if (at + 1 >= text.Length || text[at + 1] != '=')
                {
                    throw new QueryException("Unexpected “!”", start + 1);
                }

                tokens.Add(new Token(Piece.Operator, "!=", start));
                at += 2;
            }
            else
            {
                while (at < text.Length && !char.IsWhiteSpace(text[at]) && !"(),=\"~!".Contains(text[at], StringComparison.Ordinal))
                {
                    at++;
                }

                tokens.Add(new Token(Piece.Word, text[start..at], start));
            }
        }

        return tokens;
    }

    /// <summary>The text between two quotes, where a backslash makes the next character itself.</summary>
    private static string Quoted(string text, ref int at)
    {
        var start = at;
        var value = new System.Text.StringBuilder();
        for (at++; at < text.Length; at++)
        {
            if (text[at] == '"')
            {
                at++;
                return value.ToString();
            }

            if (text[at] == '\\' && at + 1 < text.Length)
            {
                at++;
            }

            value.Append(text[at]);
        }

        throw new QueryException("This quote is never closed", start + 1);
    }

    private sealed record Token(Piece Piece, string Text, int At);

    /// <param name="end">Where the query ends, for what is missing after its last token.</param>
    private sealed class Reader(List<Token> tokens, int end, IReadOnlyDictionary<string, int> tags)
    {
        private int at;

        public Token? Next => at < tokens.Count ? tokens[at] : null;

        /// <summary>Conditions joined by <c>or</c>.</summary>
        public TagCondition Either(int depth)
        {
            List<TagCondition> parts = [Both(depth)];
            while (Reads("or"))
            {
                at++;
                parts.Add(Both(depth));
            }

            return parts.Count == 1 ? parts[0] : new AnyOf(parts);
        }

        /// <summary>Conditions joined by <c>and</c>.</summary>
        private TagCondition Both(int depth)
        {
            List<TagCondition> parts = [Negated(depth)];
            while (Reads("and"))
            {
                at++;
                parts.Add(Negated(depth));
            }

            return parts.Count == 1 ? parts[0] : new AllOf(parts);
        }

        private TagCondition Negated(int depth)
        {
            if (Reads("not"))
            {
                Deeper(depth);
                at++;
                return new NotOf(Negated(depth + 1));
            }

            if (Next?.Piece != Piece.Open)
            {
                return Condition();
            }

            Deeper(depth);
            at++;
            var group = Either(depth + 1);
            Expect(Next?.Piece == Piece.Close, "Expected “)” to close this group");
            at++;
            return group;
        }

        private TagCondition Condition()
        {
            var field = Next;
            Expect(field is not null, "The query ends too early");
            Expect(field!.Piece == Piece.Word, $"Expected a field, found “{field.Text}”");
            at++;
            var name = field.Text.ToLowerInvariant();
            if (name == "tags")
            {
                Expect(Reads("has"), "After tags, write has, has all or has any");
                at++;
                if (!Reads("all") && !Reads("any"))
                {
                    return Tag();
                }

                var all = Reads("all");
                at++;
                return all ? new AllOf(Tags()) : new AnyOf(Tags());
            }

            if (name is not ("kind" or "title" or "status"))
            {
                throw new QueryException($"Unknown field “{field.Text}”. Use tags, kind, title or status", field.At + 1);
            }

            var how = Next;
            Expect(how?.Piece == Piece.Operator, $"After {name}, write {Operators}");
            at++;
            var value = Value();
            var whole = how!.Text != "~";
            var holds = name switch
            {
                "kind" => Kind(value, whole),
                "title" => new Titled(value.Text, whole),
                _ => new InStatus(value.Text.Trim().Replace(' ', '-'), whole),
            };
            return how.Text == "!=" ? new NotOf(holds) : holds;
        }

        /// <summary>A record type by its name or its plural, or every type whose name contains the value.</summary>
        private static TagCondition Kind(Token value, bool whole)
        {
            var kinds = Enum.GetValues<RecordKind>();
            if (!whole)
            {
                return new AnyOf([.. kinds.Where(k => k.KebabName().Contains(value.Text, StringComparison.OrdinalIgnoreCase)).Select(k => new IsKind(k))]);
            }

            foreach (var kind in kinds)
            {
                if (value.Text.Equals(kind.KebabName(), StringComparison.OrdinalIgnoreCase) || value.Text.Equals(kind.KebabName() + "s", StringComparison.OrdinalIgnoreCase))
                {
                    return new IsKind(kind);
                }
            }

            throw new QueryException("kind is source, job or campaign", value.At + 1);
        }

        private List<TagCondition> Tags()
        {
            Expect(Next?.Piece == Piece.Open, "Expected “(” to start a list of tags");
            at++;
            List<TagCondition> listed = [Tag()];
            while (Next?.Piece == Piece.Comma)
            {
                at++;
                listed.Add(Tag());
            }

            Expect(Next?.Piece == Piece.Close, "Expected “)” to close the list");
            at++;
            return listed;
        }

        /// <summary>A tag by its name, whatever its capitals.</summary>
        private HasTag Tag()
        {
            var name = Value();
            return tags.TryGetValue(Domain.Tags.Tag.LookupOf(name.Text), out var number)
                ? new HasTag(number)
                : throw new QueryException($"No tag called “{name.Text}”", name.At + 1);
        }

        private Token Value()
        {
            var value = Next;
            Expect(value is not null, "Expected a value at the end");
            Expect(value!.Piece is Piece.Word or Piece.Quoted, $"Expected a value, found “{value.Text}”");
            at++;
            return value;
        }

        /// <summary>The next token is this word of the language, whatever its capitals. A quoted word is a value.</summary>
        private bool Reads(string word) => Next is { Piece: Piece.Word } next && next.Text.Equals(word, StringComparison.OrdinalIgnoreCase);

        /// <summary>Says what is wrong at the next token, or at the end of the query when there is none.</summary>
        private void Expect(bool met, string otherwise)
        {
            if (!met)
            {
                throw new QueryException(otherwise, (Next?.At ?? end) + 1);
            }
        }

        private void Deeper(int depth) => Expect(depth < Deepest, TooDeep);
    }
}
