using Fonti.Application.Tags;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;

namespace Fonti.Api;

/// <summary>The tag catalog, creating and editing a tag (L2-078), merging and deleting one (L2-082), the tags of one source, job run or campaign (L2-077), and finding records by tag, with pills (L2-079) or a typed query (L2-081).</summary>
public static class TagEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/tags", (RecordTags tags, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => tags.ListAsync(cancellationToken)));
        app.MapPost("/api/tags", (TagDraft body, TagCatalog catalog, CancellationToken cancellationToken) =>
            SourceManagementEndpoints.CreatedAsync(() => catalog.CreateAsync(body, cancellationToken), tag => $"/api/tags/{tag.Id}"));
        app.MapPut("/api/tags/{id}", (string id, TagDraft body, TagCatalog catalog, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => catalog.EditAsync(id, body, cancellationToken)));
        app.MapGet("/api/tags/{id}/use", (string id, TagRemoval removal, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => removal.UseAsync(id, cancellationToken)));
        app.MapPost("/api/tags/{id}/merge", (string id, MergeBody body, TagRemoval removal, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => removal.MergeAsync(id, body.Into, cancellationToken)));
        app.MapDelete("/api/tags/{id}", (string id, TagRemoval removal, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => removal.DeleteAsync(id, cancellationToken)));
        app.MapGet("/api/tagged", (
                TagSearch finder, CancellationToken cancellationToken, string? has = null, [FromQuery(Name = "not")] string? leftOut = null, string? match = null,
                string? search = null, string? kinds = null, int page = 1, string? query = null) =>
            SourceEndpoints.AnswerAsync(() => finder.FindAsync(new TagSearchRequest(has, leftOut, match, search, kinds, page, query), cancellationToken)));
        app.MapGet("/api/tagged/{kind}/{id}", (string kind, string id, RecordTags tags, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => tags.OfAsync(kind, id, cancellationToken)));
        app.MapPost("/api/tagged/{kind}/{id}", (string kind, string id, TagBody body, RecordTags tags, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => tags.AddAsync(kind, id, body.Name, cancellationToken)));
        app.MapDelete("/api/tagged/{kind}/{id}/{tagId}", (string kind, string id, string tagId, RecordTags tags, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => tags.RemoveAsync(kind, id, tagId, cancellationToken)));
    }
}

/// <param name="Into">The ID of the tag that stays.</param>
public sealed record MergeBody(string? Into);

/// <param name="Name">The tag to assign, by its name.</param>
public sealed record TagBody(string? Name);
