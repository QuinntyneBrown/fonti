using Fonti.Application;
using Fonti.Application.Adapters;
using Fonti.Application.Sources;
using Fonti.Domain.Sources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>What the source drawer can do to a source (L2-055, L2-009, L2-013, L2-014, L2-018).</summary>
public static class SourceActionEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapPost("/api/sources/{id}/approve", (string id, ApproveBody body, ApproveSourceHandler handler, SourceViews views, CancellationToken cancellationToken) =>
            ActAsync(id, views, () => handler.HandleAsync(new ApproveSource(id, body.Terms), cancellationToken), cancellationToken));
        app.MapPost("/api/sources/{id}/reject", (string id, RejectBody body, RejectSourceHandler handler, SourceViews views, CancellationToken cancellationToken) =>
            ActAsync(id, views, () => handler.HandleAsync(new RejectSource(id, body.Reason), cancellationToken), cancellationToken));
        app.MapPost("/api/sources/{id}/retire", (string id, RetireSourceHandler handler, SourceViews views, CancellationToken cancellationToken) =>
            ActAsync(id, views, () => handler.HandleAsync(new RetireSource(id), cancellationToken), cancellationToken));
        app.MapPost("/api/sources/{id}/schedule", (string id, ScheduleBody body, ScheduleSourceHandler handler, SourceViews views, CancellationToken cancellationToken) =>
            ActAsync(id, views, () => handler.HandleAsync(new ScheduleSource(id, body.Every ?? string.Empty), cancellationToken), cancellationToken));
        app.MapPost("/api/sources/{id}/fixture", (string id, RecordFixtureHandler handler, CancellationToken cancellationToken) =>
            AnswerAsync(async () =>
            {
                var recorded = await handler.HandleAsync(id, cancellationToken);
                return new FixtureView(recorded.Fixture.Expected.Count, recorded.Fixture.Url.ToString());
            }));
        app.MapPost("/api/sources/{id}/test", (string id, TestAdapterHandler handler, CancellationToken cancellationToken) =>
            AnswerAsync(async () =>
            {
                var test = await handler.HandleAsync(id, cancellationToken);
                return new TestView(test.Passed, test.Expected, test.Found, test.Problems);
            }));
        app.MapPost("/api/sources/{id}/adapter", (string id, AdapterGenerations generations) =>
            Results.Accepted($"/api/sources/{id}/adapter", GenerationView.Of(generations.Start(id))));
        app.MapGet("/api/sources/{id}/adapter", (string id, AdapterGenerations generations) =>
            generations.Find(id) is { } generation ? Results.Ok(GenerationView.Of(generation)) : Results.NoContent());
    }

    /// <summary>Does what the owner asked, then answers with the source as the drawer shows it.</summary>
    private static Task<IResult> ActAsync(string id, SourceViews views, Func<Task<Source>> act, CancellationToken cancellationToken) =>
        AnswerAsync(async () =>
        {
            await act();
            return await views.FindAsync(id, cancellationToken);
        });

    private static async Task<IResult> AnswerAsync<T>(Func<Task<T>> answer)
    {
        try
        {
            return Results.Ok(await answer());
        }
        catch (SourceNotFoundException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (FontiException problem)
        {
            return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}

public sealed record ApproveBody(TermsVerdict? Terms);

public sealed record RejectBody(string? Reason);

/// <param name="Every">An interval such as 30m, 6h or 1d.</param>
public sealed record ScheduleBody(string? Every);

/// <summary>A fixture that was recorded: how many items its adapter found, and where it asked.</summary>
public sealed record FixtureView(int Items, string Url);

public sealed record TestView(bool Passed, int Expected, int Found, IReadOnlyList<string> Problems);

/// <summary>How generating an adapter is going.</summary>
/// <param name="Step">The step that started last, or null if none did.</param>
/// <param name="Registered">Whether the adapter passed and was registered, or null while it runs or if it never ran.</param>
/// <param name="Problems">What was wrong with the last try.</param>
/// <param name="Error">Why it could not start or carry on.</param>
public sealed record GenerationView(
    bool Running, GenerationStep? Step, bool? Registered, int Items, IReadOnlyList<string> Problems, string? CodePath, string? Error)
{
    public static GenerationView Of(Generation generation) => new(
        generation.Running,
        generation.Step,
        generation.Running ? null : generation.Result?.Registered,
        generation.Result?.Items ?? 0,
        generation.Result?.Problems ?? [],
        generation.Result?.CodePath,
        generation.Error ?? (generation.Completion.IsFaulted ? "Generating the adapter failed. The log has the details." : null));
}
