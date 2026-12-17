// Acceptance Test
// Traces to: L2-036, L2-031
// Description: every discovery, job and import leaves a run record, whether it succeeds, fails or
// is stopped, with its requests counted and secrets masked.

using Fonti.Application;
using Fonti.Application.Runs;
using Fonti.Application.Secrets;
using Fonti.Domain.Runs;
using Fonti.Infrastructure.Catalog;
using Fonti.Infrastructure.Http;
using Fonti.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class RunRecordTests : IDisposable
{
    private readonly FakeClock clock = new();
    private readonly MemoryCatalog catalog = new();
    private readonly SecretMasker masker = new();
    private readonly CatalogRunStore store;
    private readonly RunRecorder recorder;

    public RunRecordTests()
    {
        store = new CatalogRunStore(catalog);
        recorder = new RunRecorder(store, masker, clock, NullLogger<RunRecorder>.Instance);
    }

    public void Dispose() => catalog.Dispose();

    [Theory]
    [InlineData(RunKind.Job, "src_0001", "gta-pregnancy-early-years")]
    [InlineData(RunKind.Discovery, null, "toronto-public-library-events")]
    [InlineData(RunKind.Import, null, "gta-pregnancy-early-years")]
    public async Task A_run_that_succeeds_is_recorded_in_full(RunKind kind, string? source, string topic)
    {
        var started = clock.GetUtcNow();

        await recorder.RecordAsync(new RunSubject(kind, source, topic), async (scope, _) =>
        {
            Assert.Equal(RunResult.Running, (await Only()).Result);
            await SendTwoRequests();
            clock.Advance(TimeSpan.FromSeconds(38));
            return new RunOutcome(12, "output/events.json");
        }, default);

        var run = await Only();
        Assert.Equal("run_0001", run.Id);
        Assert.Equal((kind, source, topic), (run.Kind, run.SourceId, run.Topic));
        Assert.Equal((started, started.AddSeconds(38)), (run.StartedAt, run.EndedAt!.Value));
        Assert.Equal((RunResult.Succeeded, 12, 2, "output/events.json", null), (run.Result, run.Count, run.Requests, run.OutputPath, run.Error));
    }

    [Fact]
    public async Task A_run_that_finds_nothing_new_says_so()
    {
        await recorder.RecordAsync(Job, (_, _) => Task.FromResult(new RunOutcome(0)), default);

        Assert.Equal(RunResult.NothingNew, (await Only()).Result);
    }

    [Fact]
    public async Task A_run_that_fails_keeps_its_error_with_secrets_masked()
    {
        masker.Register("not-a-real-key");

        var returned = await recorder.RecordAsync(Job, async (_, _) =>
        {
            await SendTwoRequests();
            throw new FontiException("GET https://a.example/?key=not-a-real-key failed");
        }, default);

        var run = await Only();
        Assert.Equal((RunResult.Failed, "GET https://a.example/?key=*** failed", 2), (run.Result, run.Error, run.Requests));
        Assert.NotNull(run.EndedAt);
        Assert.Equal(RunResult.Failed, returned.Result);
        Assert.DoesNotContain("not-a-real-key", catalog.Dump("Runs"));
    }

    [Fact]
    public async Task A_run_that_is_stopped_is_recorded_as_cancelled()
    {
        using var stop = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => recorder.RecordAsync(Job, (_, token) =>
        {
            stop.Cancel();
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new RunOutcome(1));
        }, stop.Token));

        var run = await Only();
        Assert.Equal(RunResult.Cancelled, run.Result);
        Assert.NotNull(run.EndedAt);
    }

    [Fact]
    public async Task Runs_at_the_same_time_count_their_own_requests()
    {
        await Task.WhenAll(
            recorder.RecordAsync(Job, async (_, _) => { await SendTwoRequests(); await Task.Yield(); await SendTwoRequests(); return new RunOutcome(1); }, default),
            recorder.RecordAsync(Job with { SourceId = "src_0002" }, async (_, _) => { await Task.Yield(); await SendTwoRequests(); return new RunOutcome(1); }, default));

        var runs = (await store.ListAsync(new RunFilter(), default)).ToDictionary(r => r.SourceId!, r => r.Requests);
        Assert.Equal((4, 2), (runs["src_0001"], runs["src_0002"]));
    }

    [Fact]
    public async Task The_last_50_runs_are_listed_newest_first_and_filtered()
    {
        for (var i = 1; i <= 60; i++)
        {
            clock.Advance(TimeSpan.FromMinutes(1));
            var fails = i % 10 == 0;
            await recorder.RecordAsync(Job with { SourceId = i % 2 == 0 ? "src_0002" : "src_0001" },
                (_, _) => fails ? throw new FontiException("Broken") : Task.FromResult(new RunOutcome(1)), default);
        }

        var all = await store.ListAsync(new RunFilter(), default);
        Assert.Equal((50, "run_0060", "run_0011"), (all.Count, all[0].Id, all[^1].Id));
        Assert.All(await store.ListAsync(new RunFilter { SourceId = "src_0001" }, default), r => Assert.Equal("src_0001", r.SourceId));
        Assert.Equal(6, (await store.ListAsync(new RunFilter { FailedOnly = true }, default)).Count);
        Assert.Empty(await store.ListAsync(new RunFilter { SourceId = "src_0001", FailedOnly = true }, default));
    }

    private static RunSubject Job => new(RunKind.Job, "src_0001", "gta-pregnancy-early-years");

    private async Task<Run> Only() => Assert.Single(await store.ListAsync(new RunFilter(), default));

    private async Task SendTwoRequests()
    {
        // Sent through the handler that every request passes.
        using var client = new HttpMessageInvoker(new RequestLogHandler(NullLogger<RequestLogHandler>.Instance, clock) { InnerHandler = new FakeWeb(clock) });
        await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, "https://library.example/a"), default);
        await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, "https://library.example/b"), default);
    }
}
