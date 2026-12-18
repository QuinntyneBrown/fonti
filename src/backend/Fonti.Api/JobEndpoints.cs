using Fonti.Application;
using Fonti.Application.Jobs;
using Fonti.Application.Sources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>The Jobs screen, the run page, and Run now, Run all due and Cancel (L2-054).</summary>
public static class JobEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/jobs", async (JobViews views, CancellationToken cancellationToken, string? result = null, string? search = null, int page = 1, string? topic = null) =>
            Enum.TryParse<JobTab>(result ?? nameof(JobTab.All), ignoreCase: true, out var tab) && Enum.IsDefined(tab)
                ? Results.Ok(await views.ListAsync(new JobQuery(tab, search, page, topic), cancellationToken))
                : Results.Problem(title: "No such result. Use all, running, queued, succeeded, failed or cancelled.", statusCode: StatusCodes.Status400BadRequest));
        app.MapGet("/api/jobs/due", (JobViews views, CancellationToken cancellationToken) => AnswerAsync(() => views.DueAsync(cancellationToken)));
        app.MapPost("/api/jobs/due", (JobActions actions, CancellationToken cancellationToken) =>
            AnswerAsync(async () => new QueuedView(await actions.RunDueAsync(cancellationToken)), StatusCodes.Status202Accepted));
        app.MapPost("/api/sources/{id}/run", (string id, RunBody? body, JobActions actions, CancellationToken cancellationToken) =>
            AnswerAsync(async () =>
            {
                await actions.RunAsync(id, body?.Clear ?? false, cancellationToken);
                return new QueuedView(1);
            }, StatusCodes.Status202Accepted));
        app.MapGet("/api/runs/{id}", (string id, JobViews views, CancellationToken cancellationToken) => AnswerAsync(() => views.FindAsync(id, cancellationToken)));
        app.MapPost("/api/runs/{id}/cancel", (string id, JobActions actions, CancellationToken cancellationToken) =>
            AnswerAsync(async () =>
            {
                await actions.CancelAsync(id, cancellationToken);
                return new { id };
            }, StatusCodes.Status202Accepted));
        app.MapGet("/api/runs/{id}/file", async (string id, JobViews views, CancellationToken cancellationToken) =>
        {
            try
            {
                return await views.FileAsync(id, cancellationToken) is { } path
                    ? Results.File(path, "application/json", Path.GetFileName(path))
                    : Results.Problem(title: "This run wrote no file, or its file was moved.", statusCode: StatusCodes.Status404NotFound);
            }
            catch (RunNotFoundException problem)
            {
                return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status404NotFound);
            }
        });
    }

    private static async Task<IResult> AnswerAsync<T>(Func<Task<T>> answer, int status = StatusCodes.Status200OK)
    {
        try
        {
            var value = await answer();
            return status == StatusCodes.Status202Accepted ? Results.Json(value, statusCode: status) : Results.Ok(value);
        }
        catch (Exception problem) when (problem is SourceNotFoundException or RunNotFoundException)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (JobConflictException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status409Conflict);
        }
        catch (FontiException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}

/// <param name="Clear">Say first that the source no longer needs attention, as Retry does.</param>
public sealed record RunBody(bool Clear);

/// <summary>How many jobs were queued.</summary>
public sealed record QueuedView(int Queued);
