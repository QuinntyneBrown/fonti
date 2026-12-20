using Fonti.Application.Agents;
using Fonti.Application.Dashboard;
using Fonti.Domain.Agents;
using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fonti.Api.Live;

/// <summary>
/// Tells every open page through the hub when sources, jobs or campaigns change, whichever process
/// changed them, within the 2 seconds of L2-057, and each agent job's status as it changes (L2-091).
/// When fonti serve stops it says "stopping" first, so the page can say so.
/// </summary>
public sealed partial class LiveChanges(
    IServiceScopeFactory scopes, IHubContext<FontiHub> hub, AgentQueue agentJobs, IHostApplicationLifetime lifetime, TimeProvider clock, ILogger<LiveChanges> log) : BackgroundService
{
    /// <summary>How often the catalog is read for changes. Well within the 2 seconds of L2-057.</summary>
    public static readonly TimeSpan Every = TimeSpan.FromSeconds(1);

    /// <summary>The most time "stopping" may hold up fonti serve.</summary>
    private static readonly TimeSpan Telling = TimeSpan.FromSeconds(2);

    /// <summary>Agent jobs' changes, sent one at a time so that pages hear them in the order they happened.</summary>
    private readonly Channel<AgentJob> jobs = Channel.CreateUnbounded<AgentJob>(new UnboundedChannelOptions { SingleReader = true });

    private CancellationTokenRegistration stopping;
    private Task? sending;

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        agentJobs.Changed += Tell;
        sending = SendJobsAsync();

        // Before the server closes the connections, which it does before hosted services stop.
        stopping = lifetime.ApplicationStopping.Register(SayStopping);
        return base.StartAsync(cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        agentJobs.Changed -= Tell;
        jobs.Writer.TryComplete();
        if (sending is not null)
        {
            await sending.WaitAsync(Telling, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        await stopping.DisposeAsync();
        await base.StopAsync(cancellationToken);
    }

    private void SayStopping()
    {
        try
        {
            hub.Clients.Group(FontiHub.Pages).SendAsync("stopping").Wait(Telling);
        }
        catch (Exception problem)
        {
            CouldNotSend(log, problem);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every, clock);
        var last = await ReadAsync(stoppingToken);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                if (await ReadAsync(stoppingToken) is not { } now)
                {
                    continue;
                }

                if (last is not null)
                {
                    foreach (var (kind, before, after) in new[] { ("source", last.Sources, now.Sources), ("job", last.Jobs, now.Jobs), ("campaign", last.Campaigns, now.Campaigns) })
                    {
                        if (before != after)
                        {
                            await hub.Clients.Group(FontiHub.Pages).SendAsync("changed", kind, stoppingToken);
                        }
                    }
                }

                last = now;
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // fonti serve is stopping.
        }
    }

    private void Tell(AgentJob job) => jobs.Writer.TryWrite(job);

    private async Task SendJobsAsync()
    {
        await foreach (var job in jobs.Reader.ReadAllAsync())
        {
            try
            {
                await hub.Clients.Group(FontiHub.Pages).SendAsync("job", AgentJobView.Of(job));
                if (job.Status == AgentJobStatus.Queued && job.Delivery == null)
                {
                    await hub.Clients.Group(FontiHub.Agents).SendAsync("jobAvailable");
                }
            }
            catch (Exception problem)
            {
                CouldNotTell(log, problem);
            }
        }
    }

    private async Task<Marks?> ReadAsync(CancellationToken cancellationToken)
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

    [LoggerMessage(LogLevel.Warning, "The live connection could not read the catalog")]
    private static partial void CouldNotRead(ILogger log, Exception problem);

    [LoggerMessage(LogLevel.Warning, "The live connection could not send an agent job's change")]
    private static partial void CouldNotTell(ILogger log, Exception problem);

    [LoggerMessage(LogLevel.Warning, "The live connection could not tell the pages that Fonti is stopping")]
    private static partial void CouldNotSend(ILogger log, Exception problem);
}
