using Fonti.Application;
using Fonti.Application.Sources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>The Sources screen and the source drawer (L2-055, L2-065 to L2-067, L2-073 to L2-075).</summary>
public static class SourceEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/sources", (HttpRequest request, SourceViews views, CancellationToken cancellationToken) =>
            AnswerAsync(() => views.ListAsync(Criteria(request), cancellationToken)));
        app.MapGet("/api/sources/groups", (HttpRequest request, SourceViews views, CancellationToken cancellationToken, string? group = null, string? then = null) =>
            AnswerAsync(async () => new { Groups = await views.GroupAsync(Criteria(request), group ?? "", string.IsNullOrEmpty(then) ? null : then, cancellationToken) }));
        app.MapGet("/api/sources/overview", (SourceViews views, CancellationToken cancellationToken, DateTimeOffset? since = null) =>
            AnswerAsync(() => views.OverviewAsync(since, cancellationToken)));
        app.MapGet("/api/sources/troubleshoot", (SourceViews views, CancellationToken cancellationToken) =>
            AnswerAsync(() => views.TroubleshootAsync(cancellationToken)));
        app.MapGet("/api/sources/duplicates", (SourceViews views, CancellationToken cancellationToken) =>
            AnswerAsync(() => views.DuplicatesAsync(cancellationToken)));
        app.MapGet("/api/sources/export", (HttpRequest request, SourceViews views, CancellationToken cancellationToken, bool includePrivate = false, string? ids = null) =>
            AnswerAsync(() => views.ExportAsync(
                Criteria(request),
                ids?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                includePrivate,
                cancellationToken)));
        app.MapGet("/api/sources/{id}", (string id, SourceViews views, CancellationToken cancellationToken) =>
            AnswerAsync(() => views.FindAsync(id, cancellationToken)));
    }

    /// <summary>The criteria in the address, as the Sources screen keeps them there.</summary>
    internal static SourceCriteria Criteria(HttpRequest request) =>
        SourceCriteria.Parse(key => request.Query.TryGetValue(key, out var values) ? values.ToString() : null);

    internal static async Task<IResult> AnswerAsync<T>(Func<Task<T>> answer)
    {
        try
        {
            return Results.Ok(await answer());
        }
        catch (SourceNotFoundException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (NotFoundException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (Application.Tags.QueryException problem)
        {
            // A query that cannot be read says where (L2-081).
            return Results.Problem(
                title: problem.Message, statusCode: StatusCodes.Status400BadRequest, extensions: new Dictionary<string, object?> { ["position"] = problem.Position });
        }
        catch (FontiException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
