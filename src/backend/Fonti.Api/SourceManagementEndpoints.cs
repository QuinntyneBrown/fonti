using Fonti.Application;
using Fonti.Application.Sources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>Marks, bulk actions, collections and saved views (L2-063, L2-064, L2-068 to L2-072, L2-075).</summary>
public static class SourceManagementEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapPost("/api/sources/bulk", (BulkBody body, SourceBulk bulk, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => bulk.DoAsync(new BulkAction(body.Ids, body.Query, body.Action ?? "", body.Value), cancellationToken)));
        app.MapPost("/api/sources/undo", (BulkUndo undo, SourceBulk bulk, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(async () =>
            {
                await bulk.UndoAsync(undo, cancellationToken);
                return new { Undone = undo.Sources.Count + (undo.Collection is null ? 0 : 1) };
            }));
        app.MapPost("/api/sources/{id}/score", (string id, ScoreBody body, ISourceStore sources, SourceViews views, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(async () =>
            {
                string? refusal = null;
                _ = await sources.ChangeAsync(id, s => refusal = s.SetScore(body.Score, body.Reason), cancellationToken) ?? throw new SourceNotFoundException();
                return refusal is null ? await views.FindAsync(id, cancellationToken) : throw new InvalidInputException(refusal);
            }));
        app.MapPost("/api/sources/{id}/fixed", (string id, ISourceStore sources, SourceViews views, TimeProvider clock, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(async () =>
            {
                _ = await sources.ChangeAsync(id, s => s.MarkFixed(clock.GetUtcNow()), cancellationToken) ?? throw new SourceNotFoundException();
                return await views.FindAsync(id, cancellationToken);
            }));
        app.MapPost("/api/sources/{id}/keep", (string id, KeepBody body, SourceBulk bulk, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => bulk.KeepAsync(id, body.Others ?? [], cancellationToken)));

        app.MapGet("/api/collections", (SourceOrganiser organiser, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => organiser.CollectionsAsync(cancellationToken)));
        app.MapPost("/api/collections", (NameBody body, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            CreatedAsync(() => organiser.CreateCollectionAsync(body.Name, cancellationToken), c => $"/api/collections/{c.Id}"));
        app.MapPost("/api/collections/order", (OrderBody body, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(async () =>
            {
                await organiser.OrderCollectionsAsync(body.Ids ?? [], cancellationToken);
                return await organiser.CollectionsAsync(cancellationToken);
            }));
        app.MapPut("/api/collections/{id}", (string id, NameBody body, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => organiser.RenameCollectionAsync(id, body.Name, cancellationToken)));
        app.MapDelete("/api/collections/{id}", (string id, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            NoContentAsync(() => organiser.DeleteCollectionAsync(id, cancellationToken)));
        app.MapPost("/api/collections/{id}/order", (string id, OrderBody body, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            NoContentAsync(() => organiser.OrderCollectionAsync(id, body.Ids ?? [], cancellationToken)));

        app.MapGet("/api/views", (SourceOrganiser organiser, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => organiser.ViewsAsync(cancellationToken)));
        app.MapPost("/api/views", (ViewBody body, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            CreatedAsync(() => organiser.SaveViewAsync(body.Name, body.Query, cancellationToken), v => $"/api/views/{v.Id}"));
        app.MapPost("/api/views/order", (OrderBody body, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(async () =>
            {
                await organiser.OrderViewsAsync(body.Ids ?? [], cancellationToken);
                return await organiser.ViewsAsync(cancellationToken);
            }));
        app.MapPut("/api/views/{id}", (string id, ViewBody body, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => organiser.ChangeViewAsync(id, body.Name, body.Query, cancellationToken)));
        app.MapDelete("/api/views/{id}", (string id, SourceOrganiser organiser, CancellationToken cancellationToken) =>
            NoContentAsync(() => organiser.DeleteViewAsync(id, cancellationToken)));
    }

    internal static async Task<IResult> CreatedAsync<T>(Func<Task<T>> create, Func<T, string> at)
    {
        var answer = await SourceEndpoints.AnswerAsync(create);
        return answer is Microsoft.AspNetCore.Http.HttpResults.Ok<T> { Value: { } created } ? Results.Created(at(created), created) : answer;
    }

    private static async Task<IResult> NoContentAsync(Func<Task> act)
    {
        var answer = await SourceEndpoints.AnswerAsync(async () =>
        {
            await act();
            return true;
        });
        return answer is Microsoft.AspNetCore.Http.HttpResults.Ok<bool> ? Results.NoContent() : answer;
    }
}

/// <param name="Ids">The sources chosen, or null to choose by <paramref name="Query"/>.</param>
/// <param name="Query">The Sources screen's address query: every source that matches it (L2-070).</param>
public sealed record BulkBody(IReadOnlyList<string>? Ids, string? Query, string? Action, string? Value);

public sealed record ScoreBody(int? Score, string? Reason);

public sealed record KeepBody(IReadOnlyList<string>? Others);

public sealed record NameBody(string? Name);

public sealed record OrderBody(IReadOnlyList<string>? Ids);

public sealed record ViewBody(string? Name, string? Query);
