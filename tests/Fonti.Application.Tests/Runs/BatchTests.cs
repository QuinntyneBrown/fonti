// Acceptance Test
// Traces to: L2-016
// Description: a batch runs up to 4 jobs at once and never 2 against the same host, and runs every job.

using System.Collections.Concurrent;
using System.Threading.Channels;
using Fonti.Application.Runs;

namespace Fonti.Application.Tests.Runs;

public class BatchTests
{
    [Fact]
    public async Task Up_to_4_jobs_run_at_once_and_never_2_against_one_host()
    {
        string[] jobs = ["a.example/1", "a.example/2", "b.example/1", "c.example/1", "d.example/1", "e.example/1", "a.example/3"];
        var started = Channel.CreateUnbounded<string>();
        var finishing = new ConcurrentDictionary<string, TaskCompletionSource<string>>();
        var running = 0;
        var mostRunning = 0;
        var hosts = new ConcurrentDictionary<string, int>();
        var mostOnOneHost = 0;
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var batch = Batch.RunAsync(jobs, Host, async (job, _) =>
        {
            var now = Interlocked.Increment(ref running);
            InterlockedMax(ref mostRunning, now);
            InterlockedMax(ref mostOnOneHost, hosts.AddOrUpdate(Host(job), 1, (_, n) => n + 1));
            var done = finishing.GetOrAdd(job, _ => new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously));
            await started.Writer.WriteAsync(job);
            var result = await done.Task;
            hosts.AddOrUpdate(Host(job), 0, (_, n) => n - 1);
            Interlocked.Decrement(ref running);
            return result;
        }, CancellationToken.None);

        // Four start before any ends: a.example/1, b, c and d. a.example/2 waits for its host and e for a place.
        List<string> first = [];
        for (var i = 0; i < 4; i++)
        {
            first.Add(await started.Reader.ReadAsync(guard.Token));
        }

        foreach (var job in first)
        {
            Finish(job);
        }

        for (var rest = 4; rest < jobs.Length; rest++)
        {
            Finish(await started.Reader.ReadAsync(guard.Token));
        }

        var results = await batch.WaitAsync(guard.Token);

        void Finish(string job) =>
            finishing.GetOrAdd(job, _ => new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously)).SetResult(job);

        Assert.Equal(jobs, results);
        Assert.Equal(4, mostRunning);
        Assert.Equal(1, mostOnOneHost);
    }

    [Fact]
    public async Task Every_job_runs_even_when_one_fails()
    {
        var ran = new ConcurrentBag<string>();

        var batch = Batch.RunAsync(["a.example/1", "a.example/2", "b.example/1"], Host, async (job, _) =>
        {
            await Task.Yield();
            ran.Add(job);
            return job == "a.example/1" ? throw new InvalidOperationException("Broken") : job;
        }, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() => batch);
        Assert.Equal(["a.example/1", "a.example/2", "b.example/1"], ran.Order());
    }

    private static string Host(string job) => job.Split('/')[0];

    private static void InterlockedMax(ref int most, int value)
    {
        int seen;
        while (value > (seen = Volatile.Read(ref most)) && Interlocked.CompareExchange(ref most, value, seen) != seen)
        {
        }
    }
}
