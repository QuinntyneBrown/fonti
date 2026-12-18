// Acceptance Test
// Traces to: L2-032
// Description: a job reads a source of 100,000 items from a local fixture and writes all of them,
// streaming each event to its file while the source is still being read, so that the process never
// grows by 500 MB however many items the source has.

using System.Text;
using System.Text.Json;
using Fonti.Domain.Sources;
using Xunit.Abstractions;

namespace Fonti.Cli.Tests.Acceptance;

[Collection(MeasuredAlone.Name)]
public sealed class LargeSourceTests(ITestOutputHelper log) : IDisposable
{
    private const string Feed = "https://library.example/events.rss";
    private const string Rss = "application/rss+xml";
    private const int Items = 100_000;
    private const long Megabyte = 1024 * 1024;

    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void A_source_of_100000_items_streams_to_its_file_within_500_MB()
    {
        var feed = Ready();
        long writtenWhileReading = 0;
        home.Sites.Has(Feed, () => new ReadToTheEnd(feed, () => writtenWhileReading = BytesInOutput()), Rss);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        using var memory = new PeakMemory();

        var result = CliRunner.Run(home, "run", "src_0001", "--json");

        var (heap, workingSet) = memory.Stop();
        log.WriteLine($"{writtenWhileReading / Megabyte} MB written before the source ended; heap grew {heap / Megabyte} MB, working set {workingSet / Megabyte} MB");
        Assert.True(result.ExitCode == 0, result.Error);
        Assert.Equal(Items, JsonDocument.Parse(result.Output).RootElement.GetProperty("events").GetInt32());
        Assert.True(writtenWhileReading > Megabyte, $"Only {writtenWhileReading} bytes were in the file when the source had been read.");
        Assert.InRange(heap, 0, 500 * Megabyte);
        Assert.InRange(workingSet, 0, 500 * Megabyte);
    }

    /// <summary>An approved, tested source of <see cref="Items"/> dated events of about 590 bytes each, a feed of 59 MB, which it returns.</summary>
    private byte[] Ready()
    {
        CliRunner.Run(home, "sources");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var source = new Source("Library", new Uri(Feed), SourceType.Rss);
            source.AddTo(new Topic("gta-early-years", "GTA early years"));
            catalog.Add(source);
            catalog.SaveChanges();
        }

        var text = new StringBuilder("<rss version=\"2.0\" xmlns:ev=\"http://purl.org/rss/1.0/modules/event/\"><channel><title>Events</title>");
        for (var n = 1; n <= Items; n++)
        {
            text.Append($"<item><guid>https://library.example/events/{n}</guid><title>Baby story time, session {n}</title>")
                .Append($"<link>https://library.example/events/{n}</link><description>Songs, rhymes and stories for babies up to 18 months and their parents ")
                .Append($"and caregivers. Drop in; no registration is needed. Strollers can be parked by the entrance, and there is a change table in the washroom. Session {n}.</description>")
                .Append($"<ev:startdate>2027-{n % 12 + 1:00}-{n % 28 + 1:00}T{9 + (n % 8):00}:{n % 60:00}:00-05:00</ev:startdate>")
                .Append($"<ev:enddate>2027-{n % 12 + 1:00}-{n % 28 + 1:00}T{10 + (n % 8):00}:{n % 60:00}:00-05:00</ev:enddate>")
                .Append("<ev:location>Central Library, 301 Burnhamthorpe Rd W, Mississauga</ev:location></item>");
        }

        var feed = Encoding.UTF8.GetBytes(text.Append("</channel></rss>").ToString());
        home.Sites.Has(Feed, feed, Rss);
        Assert.Equal(0, CliRunner.Run(home, "source", "src_0001", "--max-size", "100").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "approve", "src_0001").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "adapter", "record", "src_0001").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "adapter", "test", "src_0001").ExitCode);
        return feed;
    }

    private long BytesInOutput() =>
        Directory.EnumerateFiles(Path.Combine(home.Path, "output"), "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);

    /// <summary>The feed, which calls back the first time it has nothing more to give.</summary>
    private sealed class ReadToTheEnd(byte[] feed, Action atTheEnd) : MemoryStream(feed, writable: false)
    {
        private bool ended;

        public override int Read(byte[] buffer, int offset, int count) => Ended(base.Read(buffer, offset, count));

        public override int Read(Span<byte> buffer) => Ended(base.Read(buffer));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Ended(await base.ReadAsync(buffer, cancellationToken));

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        private int Ended(int read)
        {
            if (read == 0 && !ended)
            {
                ended = true;
                atTheEnd();
            }

            return read;
        }
    }

    /// <summary>The most the managed heap and the process's working set grow above where they start, checked every 10 ms.</summary>
    private sealed class PeakMemory : IDisposable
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
}

/// <summary>Tests that measure memory, which run when no other test does.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class MeasuredAlone
{
    public const string Name = "Measured alone";
}
