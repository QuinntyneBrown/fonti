using System.Text.Json;
using Fonti.Cli.Tests.Acceptance;
using Fonti.Testing;
using Xunit.Abstractions;

namespace Fonti.Cli.Memory.Tests;

/// <summary>Traces to: L2-021, L2-032 — a file of 100,000 events is checked and imported one event at a time.</summary>
[Collection(MeasuredAlone.Name)]
public sealed class LargeImportTests(ITestOutputHelper log) : IDisposable
{
    private const int Events = 100_000;
    private const long Megabyte = 1024 * 1024;

    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void A_file_of_100000_events_imports_within_500_MB()
    {
        AddLocal();
        var file = Write("20261218T140000Z.json", broken: null);

        using var memory = new PeakMemory();
        var result = CliRunner.Run(home, "import", file, "--target", "local", "--json");
        var (heap, workingSet) = memory.Stop();

        log.WriteLine($"{new FileInfo(file).Length / Megabyte} MB file; heap grew {heap / Megabyte} MB, working set {workingSet / Megabyte} MB");
        Assert.Equal(0, result.ExitCode);
        Assert.Equal(Events, JsonDocument.Parse(result.Output).RootElement.GetProperty("inserted").GetInt32());
        Assert.Equal(Events, home.Imports.Table("local").Count);
        Assert.InRange(heap, 0, 500 * Megabyte);
        Assert.InRange(workingSet, 0, 500 * Megabyte);
    }

    [Fact]
    public void A_problem_in_the_last_events_of_a_large_file_imports_nothing()
    {
        AddLocal();
        var file = Write("20261218T140000Z.json", broken: Events - 2);

        var result = CliRunner.Run(home, "import", file, "--target", "local");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains($"$.events[{Events - 2}].url must be an https:// address.", result.Error);
        Assert.Empty(home.Imports.Table("local"));
    }

    private void AddLocal() =>
        Assert.Equal(0, CliRunner.Run(home, "target", "add", "local", "--kind", "sqlite", "--path", Path.Combine(home.Path, "events.db")).ExitCode);

    /// <summary>Writes the file an event at a time, so that making it does not fill the memory being measured.</summary>
    private string Write(string name, int? broken)
    {
        var path = Path.Combine(home.Path, "output", "src_0001", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var stream = File.Create(path))
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            json.WriteStartArray("events");
            for (var n = 0; n < Events; n++)
            {
                json.WriteStartObject();
                json.WriteString("externalId", $"fonti:src_0001:{n}");
                json.WriteString("title", $"Baby and me: songs, rhymes and stories for babies up to 18 months, session {n}");
                json.WriteString("start", "2026-12-19T10:30:00-05:00");
                json.WriteString("end", "2026-12-19T11:15:00-05:00");
                json.WriteString("venue", "Northern District Branch");
                json.WriteString("organiser", "Toronto Public Library, Northern District Branch children's department");
                json.WriteString("area", "Toronto");
                json.WriteString("category", "Story time");
                json.WriteNumber("price", 0);
                json.WriteNumber("ageMin", 0);
                json.WriteNumber("ageMax", 1);
                json.WriteString("url", n == broken ? $"http://library.example/events/{n}" : $"https://library.example/events/{n}");
                json.WriteString("image", $"https://library.example/images/programs/early-years/baby-and-me-story-time-{n}.jpg");
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        return path;
    }
}
