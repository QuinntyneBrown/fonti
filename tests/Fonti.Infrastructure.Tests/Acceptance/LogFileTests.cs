// Acceptance Test
// Traces to: L2-036, L2-031
// Description: log lines are JSON, one file a day, kept for 30 days, with secrets masked, and
// --verbose also prints each request. The files are what is under test, so they go to a temporary folder.

using System.Text.Json;
using Fonti.Application.Runs;
using Fonti.Application.Secrets;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Http;
using Fonti.Infrastructure.Logging;
using Fonti.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class LogFileTests : IDisposable
{
    private readonly DataFolder folder = new(Path.Combine(Path.GetTempPath(), $"fonti-test-{Guid.NewGuid():N}"));
    private readonly SecretMasker masker = new();

    public LogFileTests() => folder.Create();

    public void Dispose() => Directory.Delete(folder.Root, recursive: true);

    [Fact]
    public void Each_line_is_JSON_in_a_file_named_for_the_day()
    {
        Log(logger =>
        {
            using var scope = logger.BeginScope(new Dictionary<string, object> { ["RunId"] = "run_0001" });
            logger.LogInformation("Wrote {Count} events", 12);
        });

        var file = Assert.Single(Directory.GetFiles(folder.Logs));
        Assert.Matches(@"fonti-\d{8}\.log$", file);
        var line = JsonDocument.Parse(Assert.Single(File.ReadAllLines(file))).RootElement;
        Assert.Equal(12, line.GetProperty("Count").GetInt32());
        Assert.Equal("run_0001", line.GetProperty("RunId").GetString());
    }

    [Fact]
    public void Files_older_than_30_days_are_deleted_and_nothing_else_is()
    {
        // Serilog names and deletes its files by the computer's own clock.
        var today = TimeProvider.System.GetLocalNow().Date;
        var old = Create($"fonti-{today.AddDays(-32):yyyyMMdd}.log");
        var recent = Create($"fonti-{today.AddDays(-28):yyyyMMdd}.log");
        var other = Create("notes.txt");

        Log(logger => logger.LogInformation("Started"));

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(other));
    }

    [Theory]
    [InlineData("not-a-real-key", "https://a.example/events?key=not-a-real-key")]
    [InlineData("p@ss/w+rd=1", "https://a.example/events?key=p%40ss%2Fw%2Brd%3D1")]
    [InlineData("quo\"te\\slash", "Header X-Api-Key: quo\"te\\slash")]
    public void A_secret_never_reaches_the_file(string secret, string text)
    {
        masker.Register(secret);

        Log(logger => logger.LogError(new InvalidOperationException(text), "Failed on {Text}", text));

        var line = Assert.Single(File.ReadAllLines(Assert.Single(Directory.GetFiles(folder.Logs))));
        Assert.Contains("***", line);
        foreach (var form in new[] { secret, Uri.EscapeDataString(secret), JsonSerializer.Serialize(secret).Trim('"'), secret.Replace("\\", "\\\\").Replace("\"", "\\\"") })
        {
            Assert.DoesNotContain(form, line);
        }

        Assert.NotNull(JsonDocument.Parse(line));
    }

    [Fact]
    public async Task Each_request_is_logged_and_printed_when_verbose()
    {
        masker.Register("not-a-real-key");
        var clock = new FakeClock();
        var printed = new StringWriter();

        await LogAsync(async factory =>
        {
            var web = new FakeWeb(clock).Answers("https://a.example/?key=not-a-real-key", () => FakeWeb.Page("ok"));
            using var client = new HttpMessageInvoker(new RequestLogHandler(factory.CreateLogger<RequestLogHandler>(), clock) { InnerHandler = web });
            await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, "https://a.example/?key=not-a-real-key"), default);
            factory.CreateLogger("Other").LogInformation("Not a request");
        }, printed);

        Assert.Equal("GET https://a.example/?key=*** 200 in 0 ms", printed.ToString().Trim());
        var line = JsonDocument.Parse(File.ReadLines(Assert.Single(Directory.GetFiles(folder.Logs))).First()).RootElement;
        Assert.Equal(("GET", 200), (line.GetProperty("Method").GetString(), line.GetProperty("Status").GetInt32()));
        Assert.True(line.TryGetProperty("Duration", out _));
        Assert.Equal("https://a.example/?key=***", line.GetProperty("Url").GetString());
    }

    private void Log(Action<ILogger> write) => LogAsync(factory =>
    {
        write(factory.CreateLogger("Test"));
        return Task.CompletedTask;
    }).GetAwaiter().GetResult();

    private async Task LogAsync(Func<ILoggerFactory, Task> write, TextWriter? verbose = null)
    {
        using var factory = new SerilogLoggerFactory(FontiLog.Create(folder, masker, verbose), dispose: true);
        await write(factory);
    }

    private string Create(string name)
    {
        var path = Path.Combine(folder.Logs, name);
        File.WriteAllText(path, "{}");
        return path;
    }
}
