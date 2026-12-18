using System.Text.Json;
using Fonti.Application.Sources;
using Fonti.Domain.Sources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>The Sources screen and the source drawer (L2-055).</summary>
public static class SourceEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/sources", async (
            SourceViews views, CancellationToken cancellationToken, string? tab = null, string? search = null, int page = 1,
            string? type = null, string? topic = null, string? category = null) =>
        {
            if (!Enum.TryParse<SourceTab>(tab ?? nameof(SourceTab.All), ignoreCase: true, out var chosen) || !Enum.IsDefined(chosen))
            {
                return Results.Problem(title: "No such tab. Use all, approved, attention, review, rejected or retired.", statusCode: StatusCodes.Status400BadRequest);
            }

            SourceType? kind = null;
            if (!string.IsNullOrEmpty(type))
            {
                if (!Enum.TryParse<SourceType>(type, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed) || int.TryParse(type, out _))
                {
                    return Results.Problem(
                        title: $"No such type. Use {string.Join(", ", Enum.GetValues<SourceType>().Select(t => JsonNamingPolicy.CamelCase.ConvertName(t.ToString())))}.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                kind = parsed;
            }

            return Results.Ok(await views.ListAsync(new SourceQuery(chosen, search, page, kind, topic, category), cancellationToken));
        });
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
