using Fonti.Application.Tags;
using Microsoft.AspNetCore.Builder;

namespace Fonti.Api;

/// <summary>The tag catalog, creating and editing a tag (L2-078), and the tags of one source, job run or campaign (L2-077).</summary>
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
        app.MapGet("/api/tagged/{kind}/{id}", (string kind, string id, RecordTags tags, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => tags.OfAsync(kind, id, cancellationToken)));
        app.MapPost("/api/tagged/{kind}/{id}", (string kind, string id, TagBody body, RecordTags tags, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => tags.AddAsync(kind, id, body.Name, cancellationToken)));
        app.MapDelete("/api/tagged/{kind}/{id}/{tagId}", (string kind, string id, string tagId, RecordTags tags, CancellationToken cancellationToken) =>
            SourceEndpoints.AnswerAsync(() => tags.RemoveAsync(kind, id, tagId, cancellationToken)));
    }
}

/// <param name="Name">The tag to assign, by its name.</param>
public sealed record TagBody(string? Name);
