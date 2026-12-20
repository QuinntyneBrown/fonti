using System.Text.Json;
using Fonti.Application.Agents;
using Fonti.Domain.Agents;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fonti.Api;

public sealed class TuttiProcessor(AgentQueue queue, ITuttiClient client, TimeProvider clock, WebOptions options)
{
    public async Task ProcessAsync(string id, CancellationToken cancellationToken)
    {
        if (await queue.FindAsync(id, cancellationToken) is not { IsActive: true, Delivery: { } route } job) return;
        try
        {
            if (route.RemoteId == null)
            {
                var health = await client.ProbeAsync(route.Address, cancellationToken);
                if (health.ClientId == null)
                {
                    if (route.AllowFallback && route.SubmittedAt == null)
                        await queue.UpdateRemoteAsync(job, j => j.FallBack(), cancellationToken);
                    return;
                }

                if (route.SubmittedAt == null)
                {
                    route = route with { ClientId = health.ClientId, SubmittedAt = clock.GetUtcNow(), Port = options.Port };
                    if (await queue.UpdateRemoteAsync(job, j => j.Route(route), cancellationToken) is not { } saved) return;
                    job = saved;
                }
                else if (health.ClientId != route.ClientId || clock.GetUtcNow() - route.SubmittedAt >= TimeSpan.FromHours(23))
                {
                    await queue.UpdateRemoteAsync(job, j => j.Fail("Tutti receipt unknown. Check Tutti before retrying.", clock.GetUtcNow()), cancellationToken);
                    return;
                }

                var remote = await client.SubmitAsync(job, cancellationToken);
                await queue.UpdateRemoteAsync(job, j => j.Route(route with { RemoteId = remote }), cancellationToken);
                return;
            }

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30), clock);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            await foreach (var item in client.FollowAsync(route, linked.Token))
            {
                if (item.Data.ValueKind == JsonValueKind.Undefined)
                {
                    await queue.UpdateRemoteAsync(job, j => j.Route(route with { Cursor = null }), cancellationToken);
                    return;
                }

                if (await ApplyAsync(job, item.Data, item.Cursor, cancellationToken) is not { IsActive: true } updated) return;
                job = updated;
            }
        }
        catch (HttpRequestException e) when (route.RemoteId == null && e.StatusCode is
            System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.RequestEntityTooLarge or System.Net.HttpStatusCode.UnprocessableEntity)
        {
            await queue.UpdateRemoteAsync(job, j => j.Fail("Tutti rejected the job draft.", clock.GetUtcNow()), cancellationToken);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested && e is HttpRequestException or IOException or OperationCanceledException or JsonException)
        {
            // Keep the last durable checkpoint. The next pass uses the same key or resumes the stream.
        }
    }

    public async Task<IResult> CallbackAsync(string id, HttpRequest request, CancellationToken cancellationToken)
    {
        if (!request.Headers.TryGetValue("Tutti-Signature", out var signature)
            || await queue.FindAsync(id, cancellationToken) is not { Delivery: { RemoteId: not null } route } job)
            return Results.Unauthorized();

        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int count;
        while ((count = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + count > 4 * 1024 * 1024) return Results.StatusCode(413);
            buffer.Write(chunk, 0, count);
        }

        var body = buffer.ToArray();
        if (!client.Verify(route, signature.ToString(), body, clock.GetUtcNow())) return Results.Unauthorized();
        try
        {
            var data = JsonSerializer.Deserialize<JsonElement>(body, new JsonSerializerOptions { AllowDuplicateProperties = false });
            if (job.IsActive && Terminal(Status(data)) && await ApplyAsync(job, data, null, cancellationToken) == null)
                return Results.Conflict();
            return Results.NoContent();
        }
        catch (JsonException)
        {
            return Results.BadRequest();
        }
    }

    private static string? Status(JsonElement data) => data.ValueKind == JsonValueKind.Object &&
        data.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.String ? status.GetString() : null;

    private static bool Terminal(string? status) => status is "Succeeded" or "Failed" or "Cancelled";

    private async Task<AgentJob?> ApplyAsync(AgentJob job, JsonElement data, string? cursor, CancellationToken cancellationToken)
    {
        var status = Status(data);
        if (status == null || !data.TryGetProperty("jobId", out var id) || id.ValueKind != JsonValueKind.String
            || !id.TryGetGuid(out var remote) || job.Delivery!.RemoteId != remote) return null;
        var now = clock.GetUtcNow();
        var valid = status == "Succeeded" && data.TryGetProperty("result", out var result)
            && result.ValueKind == JsonValueKind.Object && result.TryGetProperty("output", out var output)
            && client.ValidOutput(job.Schema, output);
        return await queue.UpdateRemoteAsync(job, j =>
        {
            if (j.Status == AgentJobStatus.Queued && status is ("Running" or "Succeeded" or "Failed")) j.Claim(now);
            if (valid) j.Succeed(data.GetProperty("result").GetProperty("output").GetRawText(), now);
            else if (Terminal(status)) j.Fail(status == "Succeeded" ? "Tutti output did not match the schema." : $"Tutti job {status}.", now);
            else j.Route(j.Delivery! with { Cursor = cursor });
        }, cancellationToken);
    }
}

/// <summary>Also picks up work enqueued from a separate fonti CLI process.</summary>
public sealed class TuttiWorker(IAgentJobStore store, TuttiProcessor processor, TimeProvider clock, ILogger<TuttiWorker> log) : BackgroundService
{
    private readonly PeriodicTimer timer = new(TimeSpan.FromSeconds(2), clock);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Dictionary<string, Task> active = [];
        var last = 0;
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                foreach (var id in active.Keys.Where(id => active[id].IsCompleted).ToArray())
                    active.Remove(id);

                // Rotate after the last dispatch so long-running streams never starve later jobs.
                if (active.Count >= 16) continue;
                IReadOnlyList<AgentJob> pending;
                try
                {
                    pending = await store.PendingRemoteAsync(stoppingToken);
                }
                catch (Exception) when (!stoppingToken.IsCancellationRequested)
                {
                    log.LogWarning("Could not read pending Tutti jobs. Will check again on the next pass.");
                    continue;
                }

                var after = last;
                foreach (var job in pending.OrderBy(j => j.Number <= after))
                {
                    if (active.Count >= 16) break;
                    if (active.ContainsKey(job.Id)) continue;
                    last = job.Number;
                    active.Add(job.Id, RunAsync(job.Id, stoppingToken));
                }
            }
        }
        finally
        {
            timer.Dispose();
            await Task.WhenAll(active.Values);
        }
    }

    private async Task RunAsync(string id, CancellationToken cancellationToken)
    {
        try
        {
            await processor.ProcessAsync(id, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception)
        {
            // Exceptions from the transport may include untrusted content or credentials.
            log.LogWarning("Could not process Tutti job {JobId}. Its checkpoint is retained.", id);
        }
    }
}
