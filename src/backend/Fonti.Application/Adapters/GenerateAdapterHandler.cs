using Fonti.Application.Fetching;
using Fonti.Application.Secrets;
using Fonti.Application.Sources;
using Fonti.Domain.Sources;

namespace Fonti.Application.Adapters;

/// <summary>How generating an adapter went.</summary>
/// <param name="Problems">What was wrong with the last try. Empty if the adapter was registered.</param>
/// <param name="CodePath">Where the registered adapter's code is.</param>
public sealed record GeneratedAdapter(Source Source, int Tries, int Items, IReadOnlyList<string> Problems, string? CodePath)
{
    public bool Registered => Problems.Count == 0;
}

/// <summary>The steps of generating an adapter, in order. Writing the adapter also writes its test.</summary>
public enum GenerationStep
{
    Record,
    Write,
    Check,
    Test,
}

/// <summary>
/// Has the agent write an adapter for a source that no built-in adapter fits, and registers it only
/// if it passes the safety check and its test against a fixture (L2-013, L2-030).
/// </summary>
public sealed class GenerateAdapterHandler(
    ISourceStore sources, IAdapters adapters, IAdapterWriter writer, IFixtureStore files, IPoliteHttpClient http, FixtureScrubber scrubber, TimeProvider clock)
{
    /// <summary>The agent gets a second try, told what was wrong with the first.</summary>
    public const int MostTries = 2;

    /// <param name="progress">Told as each step starts, for the web interface's live steps.</param>
    public async Task<GeneratedAdapter> HandleAsync(string sourceId, CancellationToken cancellationToken, IProgress<GenerationStep>? progress = null)
    {
        var source = await sources.FindAsync(sourceId, cancellationToken) ?? throw new SourceNotFoundException();
        RunGate.CheckApproved(source);
        if (adapters.For(source) is { } builtIn && builtIn.Id != Source.GeneratedAdapter)
        {
            throw new InvalidInputException($"{source.Id} has the built-in {builtIn.Id} adapter, so there is no adapter to generate.");
        }

        progress?.Report(GenerationStep.Record);
        var recorded = await RecordAsync(source, cancellationToken);
        WrittenAdapter? written = null;
        IReadOnlyList<string> problems = [];
        for (var tries = 1; tries <= MostTries; tries++)
        {
            progress?.Report(GenerationStep.Write);
            written = await writer.WriteAsync(new AdapterBrief(source, recorded, written, problems), cancellationToken);
            problems = written is null ? ["The model wrote no adapter."] : await TryAsync(source, recorded with { Expected = written.Expected }, written, progress, cancellationToken);
            if (problems.Count == 0)
            {
                var fixture = recorded with { Expected = written!.Expected };
                await files.SaveAsync(source.Id, fixture, cancellationToken);
                var path = await files.SaveCodeAsync(source.Id, written.Code, cancellationToken);
                var now = clock.GetUtcNow();
                source = await sources.ChangeAsync(source.Id, s =>
                {
                    s.UseAdapter(Source.GeneratedAdapter);
                    s.TestedAdapter(passed: true, now);
                }, cancellationToken) ?? throw new SourceNotFoundException();
                return new GeneratedAdapter(source, tries, written.Expected.Count, [], path);
            }
        }

        return new GeneratedAdapter(source, MostTries, written?.Expected.Count ?? 0, problems, null);
    }

    /// <summary>One live request to the source's address, without credentials (L2-014, L2-031).</summary>
    private async Task<Fixture> RecordAsync(Source source, CancellationToken cancellationToken)
    {
        var recording = new RecordingClient(new SourceClient(http, source.MaxBytes), scrubber);
        await (await recording.FetchAsync(new FetchRequest(source.EntryUrl), cancellationToken)).DisposeAsync();
        var (url, status, headers, body) = recording.Recorded!.Value;
        return new Fixture(url, clock.GetUtcNow(), status, headers, body, []);
    }

    private async Task<IReadOnlyList<string>> TryAsync(Source source, Fixture fixture, WrittenAdapter written, IProgress<GenerationStep>? progress, CancellationToken cancellationToken)
    {
        if (written.Expected.Count == 0)
        {
            return ["The test expects no items, so it cannot show that the adapter works."];
        }

        progress?.Report(GenerationStep.Check);
        var built = adapters.Build(written.Code);
        if (built.Reader is not { } reader)
        {
            return built.Problems;
        }

        progress?.Report(GenerationStep.Test);
        var (_, problems) = await AdapterRun.TestAsync(() => reader.ReadAsync(source, null, new ReplayClient(fixture, scrubber), cancellationToken), fixture);
        return problems;
    }
}
