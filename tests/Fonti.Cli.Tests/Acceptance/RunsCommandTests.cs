// Acceptance Test
// Traces to: L2-036, L2-031
// Description: fonti runs lists runs with filters, every command writes JSON log lines, and a
// configured secret never appears in what a command prints.

using System.Text.Json;
using Fonti.Domain.Runs;

namespace Fonti.Cli.Tests.Acceptance;

public class RunsCommandTests
{
    [Fact]
    public void Without_runs_the_list_says_so()
    {
        using var home = new TemporaryHome();

        var result = CliRunner.Run(home, "runs");

        Assert.Equal((0, "No runs yet."), (result.ExitCode, result.Output.Trim()));
        Assert.Equal("[]", CliRunner.Run(home, "runs", "--json").Output.Trim());
    }

    [Fact]
    public void Runs_are_listed_newest_first_with_their_results()
    {
        using var home = new TemporaryHome();
        Seed(home);

        var lines = CliRunner.Run(home, "runs").Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Matches(@"^ID\s+KIND\s+SOURCE OR TOPIC\s+STARTED\s+TOOK\s+RESULT\s+COUNT\s+REQUESTS", lines[0]);
        Assert.Matches(@"^run_0002\s+Job\s+src_0002\s+.*12 s\s+Failed\s+0\s+4", lines[1]);
        Assert.Contains("Blocked by robots.txt", lines[2]);
        Assert.Matches(@"^run_0001\s+Job\s+src_0001\s+.*1 min 4 s\s+Succeeded\s+23\s+2", lines[3]);
    }

    [Fact]
    public void Filters_narrow_the_list()
    {
        using var home = new TemporaryHome();
        Seed(home);

        Assert.Equal(["run_0002"], Ids(CliRunner.Run(home, "runs", "--failed", "--json")));
        Assert.Equal(["run_0001"], Ids(CliRunner.Run(home, "runs", "--source", "src_0001", "--json")));
        Assert.Contains("No runs match.", CliRunner.Run(home, "runs", "--source", "src_0001", "--failed").Output);
    }

    [Fact]
    public void Every_command_writes_JSON_log_lines()
    {
        using var home = new TemporaryHome();

        CliRunner.Run(home, "config", "set", "contact", "you@example.com");

        var lines = File.ReadAllLines(Assert.Single(Directory.GetFiles(Path.Combine(home.Path, "logs"), "fonti-*.log")));
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.NotNull(JsonDocument.Parse(line)));
        Assert.Contains(lines, line => line.Contains("config set") && line.Contains("\"ExitCode\":0"));
    }

    [Fact]
    public void A_configured_secret_is_masked_in_what_a_command_prints()
    {
        using var home = new TemporaryHome { Variables = { ["TPL_API_KEY"] = "claude-not-a-real-key" } };
        CliRunner.Run(home, "sources");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var source = new Fonti.Domain.Sources.Source("Library", new Uri("https://library.example/api"), Fonti.Domain.Sources.SourceType.JsonApi);
            source.UseApiKey(new Fonti.Domain.Secrets.SecretRef("TPL_API_KEY"));
            catalog.Add(source);
            catalog.SaveChanges();
        }

        var result = CliRunner.Run(home, "config", "set", "model", "claude-not-a-real-key");

        Assert.DoesNotContain("not-a-real-key", result.Output + result.Error);
        Assert.Contains("***", result.Output);
    }

    private static List<string> Ids(CliResult result) =>
        JsonDocument.Parse(result.Output).RootElement.EnumerateArray().Select(r => r.GetProperty("id").GetString()!).ToList();

    private static void Seed(TemporaryHome home)
    {
        CliRunner.Run(home, "runs");
        using var catalog = home.Catalog.CreateDbContext();
        var start = new DateTimeOffset(2026, 12, 17, 14, 0, 0, TimeSpan.Zero);
        var first = new Run(RunKind.Job, "src_0001", "gta", start);
        first.Succeed(23, "output/a.json", 2, start.AddSeconds(64));
        var second = new Run(RunKind.Job, "src_0002", "gta", start.AddHours(1));
        second.Fail("Blocked by robots.txt", 4, start.AddHours(1).AddSeconds(12));
        catalog.Runs.Add(first);
        catalog.SaveChanges();
        catalog.Runs.Add(second);
        catalog.SaveChanges();
    }
}
