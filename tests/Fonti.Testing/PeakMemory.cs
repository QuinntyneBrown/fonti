namespace Fonti.Testing;

/// <summary>The most the managed heap and the process's working set grow above where they start, checked every 10 ms.</summary>
public sealed class PeakMemory : IDisposable
{
    private readonly long heapAtStart = GC.GetTotalMemory(forceFullCollection: false);
    private readonly long workingSetAtStart = Environment.WorkingSet;
    private readonly CancellationTokenSource stop = new();
    private readonly Task watching;
    private long heap;
    private long workingSet;

    public PeakMemory() => watching = Task.Run(Watch);

    public (long Heap, long WorkingSet) Stop()
    {
        stop.Cancel();
        watching.Wait();
        return (heap, workingSet);
    }

    public void Dispose() => stop.Dispose();

    private async Task Watch()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(10));
        do
        {
            heap = Math.Max(heap, GC.GetTotalMemory(forceFullCollection: false) - heapAtStart);
            workingSet = Math.Max(workingSet, Environment.WorkingSet - workingSetAtStart);
        }
        while (await Next(timer));
    }

    private async Task<bool> Next(PeriodicTimer timer)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stop.Token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}

