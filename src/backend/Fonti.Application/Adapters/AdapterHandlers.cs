using Fonti.Application.Fetching;
using Fonti.Application.Secrets;
using Fonti.Application.Sources;
using Fonti.Domain.Sources;

namespace Fonti.Application.Adapters;

/// <summary>What a recording saved.</summary>
public sealed record RecordedFixture(Source Source, AdapterInfo Adapter, Fixture Fixture, string Path);

/// <summary>Records a source's fixture from one live request (L2-014).</summary>
public sealed class RecordFixtureHandler(
    ISourceStore sources, IAdapters adapters, IFixtureStore fixtures, IPoliteHttpClient http, FixtureScrubber scrubber, TimeProvider clock)
{
    public async Task<RecordedFixture> HandleAsync(string sourceId, CancellationToken cancellationToken)
    {
        var source = await sources.FindAsync(sourceId, cancellationToken) ?? throw new SourceNotFoundException();
        RunGate.CheckApproved(source);
        var adapter = RunGate.AdapterOf(source, adapters);
        var recording = new RecordingClient(new SourceClient(http, source.MaxBytes), scrubber);
        var items = await AdapterRun.ReadAsync(adapters, source, recording, cancellationToken);
        if (recording.Recorded is not { } response)
        {
            throw new AdapterException("The adapter made no request, so there is nothing to record.");
        }

        if (items.Count == 0)
        {
            throw new AdapterException("The adapter found no items, so no fixture was saved. Try again when the source lists some.");
        }

        var fixture = new Fixture(response.Url, clock.GetUtcNow(), response.Status, response.Headers, response.Body, items);

        // The source needs a new test before the fixture changes, so that it never runs on an old result.
        source = await sources.ChangeAsync(sourceId, s => s.RecordedFixture(adapter.Id), cancellationToken) ?? throw new SourceNotFoundException();
        return new RecordedFixture(source, adapter, fixture, await fixtures.SaveAsync(source.Id, fixture, cancellationToken));
    }
}

/// <summary>How an adapter did against its fixture.</summary>
/// <param name="Problems">Empty if it passed.</param>
public sealed record AdapterTest(Source Source, AdapterInfo Adapter, int Expected, int Found, IReadOnlyList<string> Problems)
{
    public bool Passed => Problems.Count == 0;
}

/// <summary>Runs a source's adapter on its fixture, with no network, and compares the items (L2-011, L2-014).</summary>
public sealed class TestAdapterHandler(ISourceStore sources, IAdapters adapters, IFixtureStore fixtures, FixtureScrubber scrubber, TimeProvider clock)
{
    public async Task<AdapterTest> HandleAsync(string sourceId, CancellationToken cancellationToken)
    {
        var source = await sources.FindAsync(sourceId, cancellationToken) ?? throw new SourceNotFoundException();
        var adapter = RunGate.AdapterOf(source, adapters);
        var fixture = await fixtures.LoadAsync(source.Id, cancellationToken)
            ?? throw new InvalidInputException($"Record a fixture first: fonti adapter record {source.Id}");
        var (found, problems) = await AdapterRun.TestAsync(
            () => adapters.ReadAsync(source, null, new ReplayClient(fixture, scrubber), cancellationToken), fixture);
        var passed = problems.Count == 0;
        source = await sources.ChangeAsync(source.Id, s => s.TestedAdapter(passed, clock.GetUtcNow()), cancellationToken) ?? source;
        return new AdapterTest(source, adapter, fixture.Expected.Count, found.Count, problems);
    }
}

internal static class AdapterRun
{
    /// <summary>Every item, up to where a fixture ends.</summary>
    public static Task<IReadOnlyList<SourceItem>> ReadAsync(IAdapters adapters, Source source, IPoliteHttpClient http, CancellationToken cancellationToken) =>
        ReadAsync(adapters.ReadAsync(source, null, http, cancellationToken));

    /// <summary>Runs the reading on a fixture with no network, and says what went wrong (L2-011, L2-014).</summary>
    public static async Task<(IReadOnlyList<SourceItem> Found, List<string> Problems)> TestAsync(Func<IAsyncEnumerable<SourceItem>> read, Fixture fixture)
    {
        List<string> problems = [];
        IReadOnlyList<SourceItem> found = [];
        using (var watch = NetworkWatch.Begin())
        {
            try
            {
                found = await ReadAsync(read());
            }
            catch (Exception failure) when (failure is not OperationCanceledException)
            {
                problems.Add($"The adapter failed: {failure.Message}");
            }

            if (watch.Request)
            {
                problems.Insert(0, "It made a request without the client it was given.");
            }
        }

        if (problems.Count == 0)
        {
            problems.AddRange(ItemComparison.Differences(fixture.Expected, found));
        }

        return (found, problems);
    }

    private static async Task<IReadOnlyList<SourceItem>> ReadAsync(IAsyncEnumerable<SourceItem> reading)
    {
        List<SourceItem> items = [];
        try
        {
            await foreach (var item in reading)
            {
                items.Add(item);
            }
        }
        catch (FixtureEndException)
        {
            // What came before the second request is what the fixture holds.
        }

        return items;
    }
}

internal static class ItemComparison
{
    public static IEnumerable<string> Differences(IReadOnlyList<SourceItem> expected, IReadOnlyList<SourceItem> found)
    {
        var byKey = found.GroupBy(i => i.Key).ToDictionary(g => g.Key, g => g.First());
        foreach (var twice in found.GroupBy(i => i.Key).Where(g => g.Count() > 1))
        {
            yield return $"{twice.Key} was found {twice.Count()} times.";
        }

        foreach (var want in expected)
        {
            if (!byKey.TryGetValue(want.Key, out var got))
            {
                yield return $"{want.Key} was expected, but not found.";
                continue;
            }

            foreach (var (field, wanted, actual) in Fields(want).Zip(Fields(got), (w, a) => (w.Name, w.Value, a.Value)).Where(f => f.Item2 != f.Item3))
            {
                yield return $"{want.Key}: {field} is {Quoted(actual)}, but {Quoted(wanted)} was expected.";
            }
        }

        var keys = expected.Select(i => i.Key).ToHashSet();
        foreach (var extra in found.Select(i => i.Key).Distinct().Where(key => !keys.Contains(key)))
        {
            yield return $"{extra} was found, but not expected.";
        }
    }

    private static string Quoted(string? value) => value is null ? "missing" : $"\"{value}\"";

    private static IEnumerable<(string Name, string? Value)> Fields(SourceItem item) =>
    [
        ("title", item.Title), ("url", item.Url?.AbsoluteUri), ("start", item.Start), ("end", item.End), ("venue", item.Venue),
        ("organiser", item.Organiser), ("price", item.Price), ("ages", item.Ages), ("image", item.Image?.AbsoluteUri),
        ("description", item.Description), ("published", item.Published?.ToString("O")),
    ];
}
