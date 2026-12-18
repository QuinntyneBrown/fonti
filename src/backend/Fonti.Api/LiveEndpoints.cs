using Fonti.Application.Dashboard;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fonti.Api;

/// <summary>The dashboard (L2-053), and /api/stream, which tells open screens what changed (L2-057).</summary>
public static partial class LiveEndpoints
{
    /// <summary>How often the stream looks for changes. Well within the 2 seconds of L2-057.</summary>
    public static readonly TimeSpan Every = TimeSpan.FromSeconds(1);

    public static void Map(WebApplication app)
    {
        app.MapGet("/api/dashboard", (DashboardHandler dashboard, CancellationToken cancellationToken) => dashboard.HandleAsync(cancellationToken));
        app.MapGet("/api/stream", StreamAsync);
    }

    /// <summary>
    /// Sends "source", "job" or "campaign" when something of that kind changes, as server-sent events.
    /// When fonti serve stops it sends "stopping" and ends, so the page can say so.
    /// </summary>
    private static async Task StreamAsync(
        HttpContext context, IServiceScopeFactory scopes, TimeProvider clock, IHostApplicationLifetime lifetime, ILoggerFactory logs)
    {
        var log = logs.CreateLogger("Fonti.Api.Stream");
        var response = context.Response;
        response.ContentType = "text/event-stream";
        response.Headers.CacheControl = "no-store";
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, lifetime.ApplicationStopping);
        using var timer = new PeriodicTimer(Every, clock);
        var last = await ReadAsync(scopes, log, ending.Token);
        await response.WriteAsync(": connected\n\n", ending.Token);
        await response.Body.FlushAsync(ending.Token);
        try
        {
            while (await timer.WaitForNextTickAsync(ending.Token))
            {
                if (await ReadAsync(scopes, log, ending.Token) is not { } now)
                {
                    continue;
                }

                if (last is not null)
                {
                    foreach (var (kind, before, after) in new[] { ("source", last.Sources, now.Sources), ("job", last.Jobs, now.Jobs), ("campaign", last.Campaigns, now.Campaigns) })
                    {
                        if (before != after)
                        {
                            await response.WriteAsync($"event: {kind}\ndata: {{}}\n\n", ending.Token);
                        }
                    }

                    await response.Body.FlushAsync(ending.Token);
                }

                last = now;
            }
        }
        catch (OperationCanceledException) when (ending.IsCancellationRequested)
        {
            // The page went away, or fonti serve is stopping.
        }

        if (lifetime.ApplicationStopping.IsCancellationRequested && !context.RequestAborted.IsCancellationRequested)
        {
            await response.WriteAsync("event: stopping\ndata: {}\n\n", context.RequestAborted);
            await response.Body.FlushAsync(context.RequestAborted);
        }
    }

    private static async Task<Marks?> ReadAsync(IServiceScopeFactory scopes, ILogger log, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ChangeMarks>().ReadAsync(cancellationToken);
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            // A busy catalog: look again on the next tick.
            CouldNotRead(log, problem);
            return null;
        }
    }

    [LoggerMessage(LogLevel.Warning, "The live stream could not read the catalog")]
    private static partial void CouldNotRead(ILogger log, Exception problem);
}
