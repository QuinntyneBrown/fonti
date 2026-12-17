namespace Fonti.Application.Runs;

/// <summary>Runs jobs together: up to 4 at once, and never 2 against the same host (L2-016).</summary>
public static class Batch
{
    public const int AtOnce = 4;

    /// <summary>Runs every job, even when another fails, and gives the results in the jobs' order.</summary>
    /// <exception cref="Exception">The first job that failed, after every job has ended.</exception>
    public static async Task<IReadOnlyList<TResult>> RunAsync<TJob, TResult>(
        IReadOnlyList<TJob> jobs, Func<TJob, string> hostOf, Func<TJob, CancellationToken, Task<TResult>> run, CancellationToken cancellationToken)
    {
        using var places = new SemaphoreSlim(AtOnce);
        var hosts = jobs.Select(hostOf).Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(h => h, _ => new SemaphoreSlim(1), StringComparer.OrdinalIgnoreCase);
        try
        {
            // A job first waits for its host, so that it holds no place while another job has that host.
            return await Task.WhenAll(jobs.Select(async job =>
            {
                var host = hosts[hostOf(job)];
                await host.WaitAsync(cancellationToken);
                try
                {
                    await places.WaitAsync(cancellationToken);
                    try
                    {
                        return await run(job, cancellationToken);
                    }
                    finally
                    {
                        places.Release();
                    }
                }
                finally
                {
                    host.Release();
                }
            }));
        }
        finally
        {
            foreach (var host in hosts.Values)
            {
                host.Dispose();
            }
        }
    }
}
