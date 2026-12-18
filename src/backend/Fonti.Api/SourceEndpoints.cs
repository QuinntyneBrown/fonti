using Fonti.Application.Sources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>The Sources screen and the source drawer (L2-055).</summary>
public static class SourceEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/sources", async (SourceViews views, CancellationToken cancellationToken, string? tab = null, string? search = null, int page = 1) =>
            Enum.TryParse<SourceTab>(tab ?? nameof(SourceTab.All), ignoreCase: true, out var chosen) && Enum.IsDefined(chosen)
                ? Results.Ok(await views.ListAsync(new SourceQuery(chosen, search, page), cancellationToken))
                : Results.Problem(title: "No such tab. Use all, approved, attention, review, rejected or retired.", statusCode: StatusCodes.Status400BadRequest));
        app.MapGet("/api/sources/{id}", async (string id, SourceViews views, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok(await views.FindAsync(id, cancellationToken));
            }
            catch (SourceNotFoundException problem)
            {
                return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status404NotFound);
            }
        });
    }
}
