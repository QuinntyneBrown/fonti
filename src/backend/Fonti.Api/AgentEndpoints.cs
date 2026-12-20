using Fonti.Application.Agents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

namespace Fonti.Api;

/// <summary>The agent and its jobs, for a signed-in browser (L2-090). Never a job's data.</summary>
public static class AgentEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/agent/status", (AgentStatusQuery status, CancellationToken cancellationToken) => status.ReadAsync(cancellationToken));
        app.MapGet("/api/agent/jobs", (AgentQueue queue, CancellationToken cancellationToken, int page = 1) => queue.ListAsync(page, cancellationToken));
        app.MapGet("/api/agent/jobs/{id}", async (string id, AgentQueue queue, CancellationToken cancellationToken) =>
            await queue.FindAsync(id, cancellationToken) is { } job
                ? Results.Ok(AgentJobView.Of(job))
                : Results.Problem(title: "No agent job with that ID.", statusCode: StatusCodes.Status404NotFound));
    }
}

/// <summary>When fonti serve starts, fails the jobs the last one left running (L2-090).</summary>
public sealed class AgentRecovery(AgentQueue queue) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => queue.RecoverInterruptedAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
