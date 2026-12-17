// Acceptance Test
// Traces to: L2-018
// Description: while fonti serve runs, the worker runs each approved source once its interval has
// passed since its last successful run.

using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Infrastructure;
using Fonti.Testing;
using Fonti.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fonti.Worker.Tests;

public sealed class SchedulerTests : IAsyncDisposable
{
    private readonly FakeCatalog catalog = new();
    private readonly MovableClock clock = new();
    private readonly FakeJobs jobs;
    private readonly ServiceProvider services;
    private readonly string home = Path.Combine(Path.GetTempPath(), $"fonti-test-{Guid.NewGuid():N}");

    public SchedulerTests()
    {
        jobs = new FakeJobs(this);
        var collection = new ServiceCollection().AddFontiInfrastructure(name => name == "FONTI_HOME" ? home : null).AddFontiWorker();
        catalog.Replace(collection);
        collection.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
        collection.Replace(ServiceDescriptor.Singleton<IJobRunner>(jobs));
        services = collection.BuildServiceProvider();
    }

    public async ValueTask DisposeAsync()
    {
        await services.DisposeAsync();
        if (Directory.Exists(home))
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [Fact]
    public async Task A_source_runs_when_its_interval_has_passed()
    {
        Add(every: TimeSpan.FromHours(6), approved: true);
        Add(every: null, approved: true);
        Add(every: TimeSpan.FromHours(1), approved: false);
        var scheduler = services.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<Scheduler>().Single();

        await scheduler.TickAsync(CancellationToken.None);
        clock.Advance(TimeSpan.FromHours(5));
        await scheduler.TickAsync(CancellationToken.None);
        clock.Advance(TimeSpan.FromHours(1));
        await scheduler.TickAsync(CancellationToken.None);

        Assert.Equal(["src_0001", "src_0001"], jobs.Ran);
    }

    [Fact]
    public void The_worker_checks_for_due_sources_every_minute() =>
        Assert.Equal(TimeSpan.FromMinutes(1), Scheduler.Every);

    private void Add(TimeSpan? every, bool approved)
    {
        using var context = catalog.CreateDbContext();
        var source = new Source("Events", new Uri($"https://site{context.Sources.Count() + 1}.example/events.rss"), SourceType.Rss);
        if (approved)
        {
            source.Approve(TermsVerdict.Allows, clock.GetUtcNow().AddDays(-1));
        }

        source.Schedule(every);
        context.Add(source);
        context.SaveChanges();
    }

    /// <summary>Records each job, and marks its source as run as a real job would.</summary>
    private sealed class FakeJobs(SchedulerTests test) : IJobRunner
    {
        public List<string> Ran { get; } = [];

        public async Task<JobOutcome> RunAsync(RunJob job, CancellationToken cancellationToken)
        {
            Ran.Add(job.SourceId);
            await test.services.GetRequiredService<ISourceStore>()
                .ChangeAsync(job.SourceId, source => source.Ran(new JobRun(test.clock.GetUtcNow(), Succeeded: true)), cancellationToken);
            return new JobOutcome(job.SourceId, RunResult.Succeeded, 1, null);
        }
    }
}
