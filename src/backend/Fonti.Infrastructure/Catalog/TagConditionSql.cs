using System.Globalization;
using System.Linq.Expressions;
using Fonti.Domain.Tags;

namespace Fonti.Infrastructure.Catalog;

/// <summary>A record of any kind, as far as a search by tag needs it (L2-079).</summary>
internal sealed class RecordRow
{
    /// <summary>The number in its ID: 12 for src_0012.</summary>
    public int Number { get; init; }

    /// <summary>A source's name, a job's source ID, a campaign's profile ID.</summary>
    public string Named { get; init; } = "";
}

/// <summary>
/// Turns a <see cref="TagCondition"/> into a predicate that SQLite runs, for one kind of record
/// at a time. "Has this tag" is
/// <c>Number IN (the numbers of the records of this kind that hold it)</c>: the subquery is run
/// once, and when a tag is needed SQLite reads only those records.
/// </summary>
internal static class TagConditionSql
{
    /// <summary>Where "src_", "run_" and "cmp_" end in a record's ID, and its number starts.</summary>
    public const int Prefix = 4;

    /// <summary>
    /// The number in a record's ID: 12 for src_0012. In a query SQLite computes it, as
    /// <c>CAST(substr(id, 5) AS INTEGER)</c>: see <see cref="CatalogContext"/>.
    /// </summary>
    public static int NumberIn(string id) => int.Parse(id.AsSpan(Prefix), NumberStyles.None, CultureInfo.InvariantCulture);

    /// <summary>What the condition asks of the records of one kind.</summary>
    /// <param name="profileNames">Each profile's name by its ID, for a campaign's title.</param>
    public static Expression<Func<RecordRow, bool>> Predicate(TagCondition condition, RecordKind kind, CatalogContext catalog, IReadOnlyDictionary<string, string> profileNames)
    {
        var asked = For(condition, kind);
        return IsEverything(asked) ? row => true : IsNothing(asked) ? row => false : Asked(asked, kind, catalog, profileNames);
    }

    /// <summary>
    /// The condition as it reads for one kind of record (L2-081). "Is a job" is everything for jobs
    /// and nothing for the others, and so is a status no record of the kind can have. What is left
    /// has "everything" and "nothing" only at its top.
    /// </summary>
    private static TagCondition For(TagCondition condition, RecordKind kind)
    {
        switch (condition)
        {
            case IsKind of:
                return of.Kind == kind ? Everything : Nothing;
            case InStatus status:
                return RecordFieldSql.Names(kind, status) ? status : Nothing;
            case NotOf not:
                var negated = For(not.Of, kind);
                return IsEverything(negated) ? Nothing : IsNothing(negated) ? Everything : new NotOf(negated);
            case AllOf all:
                var every = all.Of.Select(of => For(of, kind)).Where(of => !IsEverything(of)).ToList();
                return every.Exists(IsNothing) ? Nothing : every.Count == 1 ? every[0] : new AllOf(every);
            case AnyOf any:
                var some = any.Of.Select(of => For(of, kind)).Where(of => !IsNothing(of)).ToList();
                return some.Exists(IsEverything) ? Everything : some.Count == 1 ? some[0] : new AnyOf(some);
            default:
                return condition;
        }
    }

    private static readonly TagCondition Everything = new AllOf([]);
    private static readonly TagCondition Nothing = new AnyOf([]);

    private static bool IsEverything(TagCondition condition) => condition is AllOf { Of.Count: 0 };

    private static bool IsNothing(TagCondition condition) => condition is AnyOf { Of.Count: 0 };

    /// <summary>The predicate of a condition that <see cref="For"/> has read: its lists are never empty.</summary>
    private static Expression<Func<RecordRow, bool>> Asked(TagCondition condition, RecordKind kind, CatalogContext catalog, IReadOnlyDictionary<string, string> profileNames) => condition switch
    {
        HasTag has => Among(Holders(catalog, kind).Where(a => a.TagNumber == has.Number).Select(a => NumberIn(a.RecordId))),
        AllOf all => all.Of.Select(of => Asked(of, kind, catalog, profileNames)).Aggregate((a, b) => Both(a, b, Expression.AndAlso)),
        AnyOf any => any.Of.Select(of => Asked(of, kind, catalog, profileNames)).Aggregate((a, b) => Both(a, b, Expression.OrElse)),
        NotOf not => Not(Asked(not.Of, kind, catalog, profileNames)),
        Titled title => RecordFieldSql.Titled(catalog, kind, title, profileNames),
        InStatus status => RecordFieldSql.InStatus(catalog, kind, status),
        _ => throw new ArgumentOutOfRangeException(nameof(condition)),
    };

    /// <summary>The assignments of one kind of record.</summary>
    public static IQueryable<TagAssignment> Holders(CatalogContext catalog, RecordKind kind) =>
        catalog.TagAssignments.Where(a => a.Kind == kind);

    /// <summary>The record's number is one of these.</summary>
    public static Expression<Func<RecordRow, bool>> Among(IQueryable<int> numbers) => row => numbers.Contains(row.Number);

    public static Expression<Func<RecordRow, bool>> Both(
        Expression<Func<RecordRow, bool>> a, Expression<Func<RecordRow, bool>> b, Func<Expression, Expression, BinaryExpression> join) =>
        Expression.Lambda<Func<RecordRow, bool>>(join(a.Body, new Rebind(b.Parameters[0], a.Parameters[0]).Visit(b.Body)), a.Parameters);

    private static Expression<Func<RecordRow, bool>> Not(Expression<Func<RecordRow, bool>> of) =>
        Expression.Lambda<Func<RecordRow, bool>>(Expression.Not(of.Body), of.Parameters);

    /// <summary>Makes two predicates speak of the same record.</summary>
    private sealed class Rebind(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }
}
