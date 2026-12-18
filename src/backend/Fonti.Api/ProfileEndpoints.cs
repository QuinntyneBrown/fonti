using Fonti.Application;
using Fonti.Application.Profiles;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>The Profiles screen and a profile's page, and its automatic approval switch (L2-038, L2-048).</summary>
public static class ProfileEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/profiles", async (ProfileViews views, WebOptions options, CancellationToken cancellationToken) =>
            new ProfileList(options.Shown("profiles"), await views.ListAsync(cancellationToken)));

        app.MapGet("/api/profiles/{id}", (string id, ProfileViews views, CancellationToken cancellationToken) =>
            AnswerAsync(() => views.FindAsync(id, cancellationToken)));

        app.MapPost("/api/profiles/{id}/auto-approve", (string id, AutoApproveBody body, ProfileViews views, CancellationToken cancellationToken) =>
            AnswerAsync(() => views.SetAutoApproveAsync(id, body.IsOn, cancellationToken)));
    }

    private static async Task<IResult> AnswerAsync(Func<Task<ProfileDetails>> answer)
    {
        try
        {
            return Results.Json(await answer());
        }
        catch (InvalidProfileException problem)
        {
            return Results.Problem(
                title: "This profile has problems, so nothing can run for it.", statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["problems"] = problem.Problems });
        }
        catch (InvalidInputException)
        {
            return Results.Problem(title: "No profile with that ID.", statusCode: StatusCodes.Status404NotFound);
        }
    }
}

/// <param name="Folder">The profiles folder, such as ~/.fonti/profiles.</param>
public sealed record ProfileList(string Folder, IReadOnlyList<ProfileLine> Profiles);

/// <param name="IsOn">Approve sources that pass every rule.</param>
public sealed record AutoApproveBody(bool IsOn);
