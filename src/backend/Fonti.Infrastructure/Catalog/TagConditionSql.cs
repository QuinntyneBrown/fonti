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
/// Turns a <see cref="TagCondition"/> into a predicate that SQLite runs. "Has this tag" is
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

    public static Expression<Func<RecordRow, bool>> Predicate(TagCondition condition, RecordKind kind, CatalogContext catalog) => condition switch
    {
        HasTag has => Among(Holders(catalog, kind).Where(a => a.TagNumber == has.Number).Select(a => NumberIn(a.RecordId))),
        AllOf all => all.Of.Select(of => Predicate(of, kind, catalog)).Aggregate((Expression<Func<RecordRow, bool>>)(row => true), (a, b) => Both(a, b, Expression.AndAlso)),
        AnyOf any => any.Of.Select(of => Predicate(of, kind, catalog)).Aggregate((Expression<Func<RecordRow, bool>>)(row => false), (a, b) => Both(a, b, Expression.OrElse)),
        NotOf not => Not(Predicate(not.Of, kind, catalog)),
        _ => throw new ArgumentOutOfRangeException(nameof(condition)),
    };

    /// <summary>The assignments of one kind of record.</summary>
    public static IQueryable<TagAssignment> Holders(CatalogContext catalog, RecordKind kind) =>
        catalog.TagAssignments.Where(a => a.Kind == kind);

    /// <summary>The record's number is one of these.</summary>
    public static Expression<Func<RecordRow, bool>> Among(IQueryable<int> numbers) => row => numbers.Contains(row.Number);

    public static Expression<Func<RecordRow, bool>> Both(
        Expression<Func<RecordRow, bool>> a, Expression<Func<RecordRow, bool>> b, Func<Expression, Expression, BinaryExpression> join)
    {
        // "Everything and x" is x, and "nothing or x" is x: the seed of a list is dropped.
        if (a.Body is ConstantExpression)
        {
            return b;
        }

        return Expression.Lambda<Func<RecordRow, bool>>(join(a.Body, new Rebind(b.Parameters[0], a.Parameters[0]).Visit(b.Body)), a.Parameters);
    }

    private static Expression<Func<RecordRow, bool>> Not(Expression<Func<RecordRow, bool>> of) =>
        Expression.Lambda<Func<RecordRow, bool>>(Expression.Not(of.Body), of.Parameters);

    /// <summary>Makes two predicates speak of the same record.</summary>
    private sealed class Rebind(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }
}
