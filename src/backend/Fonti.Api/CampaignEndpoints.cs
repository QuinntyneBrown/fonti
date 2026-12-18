using Fonti.Application;
using Fonti.Application.Campaigns;
using Fonti.Domain.Campaigns;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

namespace Fonti.Api;

/// <summary>The Campaigns screens: list, open, start, stop and resume, by the commands' rules (L2-056, L2-044).</summary>
public static class CampaignEndpoints
{
    public const string HoursRule = "Choose from 1 hour to 30 days (720 hours).";

    public static void Map(WebApplication app)
    {
        app.MapGet("/api/campaigns", (CampaignViews views, CancellationToken cancellationToken) => views.ListAsync(cancellationToken));
        app.MapGet("/api/campaigns/{id}", (string id, CampaignViews views, CancellationToken cancellationToken) =>
            AnswerAsync(() => views.FindAsync(id, cancellationToken)));

        app.MapPost("/api/campaigns", async (
            StartBody body, StartCampaignHandler start, ICampaignStore campaigns, ICampaignRunner runner, CampaignViews views,
            IHostApplicationLifetime lifetime, CancellationToken cancellationToken) =>
        {
            if (body.Hours is < 1 or > 720)
            {
                return Results.Problem(title: HoursRule, statusCode: StatusCodes.Status400BadRequest);
            }

            if ((await campaigns.ListAsync(cancellationToken)).FirstOrDefault(c => c.ProfileId == body.Profile && c.State == CampaignState.Running) is { } running)
            {
                return Results.Problem(
                    title: "A campaign for this profile is already running.", statusCode: StatusCodes.Status409Conflict,
                    extensions: new Dictionary<string, object?> { ["campaignId"] = running.Id });
            }

            return await AnswerAsync(async () =>
            {
                var campaign = await start.HandleAsync(new StartCampaign(body.Profile, $"{body.Hours}h"), cancellationToken);
                runner.Start(campaign.Id, resume: false, lifetime.ApplicationStopping);
                return await views.FindAsync(campaign.Id, cancellationToken);
            }, StatusCodes.Status201Created);
        });

        app.MapPost("/api/campaigns/{id}/stop", (string id, StopCampaignHandler stop, CampaignViews views, CancellationToken cancellationToken) =>
            AnswerAsync(async () =>
            {
                var (campaign, result) = await stop.HandleAsync(id, cancellationToken);
                return result switch
                {
                    StopResult.AlreadyStopped => throw new CampaignConflictException($"{campaign.Id} is already stopped."),
                    StopResult.AlreadyFinished => throw new CampaignConflictException($"{campaign.Id} has ended: {campaign.Ended}."),
                    _ => new StopAnswer(await views.FindAsync(id, cancellationToken), result == StopResult.Asked),
                };
            }));

        app.MapPost("/api/campaigns/{id}/resume", (
            string id, ResumeCampaignHandler resume, ICampaignRunner runner, CampaignViews views, IHostApplicationLifetime lifetime,
            CancellationToken cancellationToken) =>
            AnswerAsync(async () =>
            {
                await resume.HandleAsync(id, cancellationToken);
                runner.Start(id, resume: false, lifetime.ApplicationStopping);
                return await views.FindAsync(id, cancellationToken);
            }));
    }

    private static async Task<IResult> AnswerAsync<T>(Func<Task<T>> answer, int status = StatusCodes.Status200OK)
    {
        try
        {
            var value = await answer();
            return value is StopAnswer stop
                ? Results.Json(stop.Details, statusCode: stop.Asked ? StatusCodes.Status202Accepted : StatusCodes.Status200OK)
                : Results.Json(value, statusCode: status);
        }
        catch (CampaignNotFoundException)
        {
            return Results.Problem(title: "No campaign with that ID.", statusCode: StatusCodes.Status404NotFound);
        }
        catch (CampaignConflictException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status409Conflict);
        }
        catch (FontiException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    /// <param name="Asked">The process running it stops it at its next checkpoint.</param>
    private sealed record StopAnswer(CampaignDetails Details, bool Asked);

    private sealed class CampaignConflictException(string message) : FontiException(message);
}

/// <param name="Profile">The profile's ID.</param>
/// <param name="Hours">How long it runs, from 1 to 720.</param>
public sealed record StartBody(string Profile, int Hours);
