// Acceptance Test
// Traces to: L2-037
// Description: every command and subcommand has help that describes each argument and option,
// --json prints one JSON document on standard output and nothing else, problems go to standard
// error, and every command ends with exit code 0, 1, 2 or 3.

using System.Text.Json;
using System.Text.RegularExpressions;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public sealed partial class CommandLineOutputTests : IDisposable
{
    private const string Profile = "gta-pregnancy-early-years";

    private readonly TemporaryHome home = new();

    public CommandLineOutputTests()
    {
        CliRunner.Run(home, "config", "set", "contact", "https://fonti.example");
        using var catalog = home.Catalog.CreateDbContext();
        catalog.Sources.Add(new Source("Library events", new Uri("https://library.example/events.rss"), SourceType.Rss));
        catalog.SaveChanges();
    }

    public void Dispose() => home.Dispose();

    [Fact]
    public void Every_command_and_subcommand_has_help_with_a_description_of_each_argument_and_option()
    {
        var commands = HelpFor([]);

        Assert.Contains(["campaign", "start"], commands, new PathComparer());
        Assert.Contains(["adapter", "generate"], commands, new PathComparer());
        Assert.Contains(["config", "set"], commands, new PathComparer());
        Assert.Contains(["target", "add"], commands, new PathComparer());
        Assert.True(commands.Count >= 25, $"Only {commands.Count} commands have help.");
    }

    [Theory]
    [InlineData("sources")]
    [InlineData("source", "src_0001")]
    [InlineData("topics")]
    [InlineData("profiles")]
    [InlineData("profile", Profile)]
    [InlineData("runs")]
    [InlineData("campaign", "status")]
    [InlineData("schedule", "src_0001", "--every", "1d")]
    [InlineData("reject", "src_0001", "--reason", "Not for this topic")]
    [InlineData("config", "set", "delay", "2")]
    [InlineData("target", "add", "local", "--kind", "sqlite", "--path", "events.db")]
    public void With_json_a_command_prints_one_JSON_document_and_nothing_else(params string[] args)
    {
        var result = CliRunner.Run(home, [.. args, "--json"]);

        Assert.Equal((0, string.Empty), (result.ExitCode, result.Error));
        using var document = JsonDocument.Parse(result.Output);
        Assert.Contains(document.RootElement.ValueKind, new[] { JsonValueKind.Object, JsonValueKind.Array });
    }

    [Fact]
    public void Json_may_come_before_the_command()
    {
        var result = CliRunner.Run(home, "--json", "sources");

        Assert.Equal(JsonValueKind.Array, JsonDocument.Parse(result.Output).RootElement.ValueKind);
    }

    [Theory]
    [InlineData(2, "source", "src_9999")]
    [InlineData(2, "profile", "no-such-profile")]
    [InlineData(2, "campaign", "stop", "cmp_9999")]
    [InlineData(2, "campaign", "start", "no-such-profile")]
    [InlineData(2, "config", "set", "colour", "blue")]
    [InlineData(2, "sources", "--state", "nonsense")]
    [InlineData(2, "run")]
    [InlineData(2, "adapter")]
    [InlineData(2)]
    public void A_problem_goes_to_standard_error_with_its_exit_code_even_with_json(int exitCode, params string[] args)
    {
        var result = CliRunner.Run(home, [.. args, "--json"]);

        Assert.Equal((exitCode, string.Empty), (result.ExitCode, result.Output));
        Assert.StartsWith("fonti: ", result.Error);
    }

    [Fact]
    public void A_profile_file_with_problems_is_a_failure_with_exit_code_1()
    {
        File.WriteAllText(Path.Combine(home.Path, "profiles", "broken.json"), "{");

        var result = CliRunner.Run(home, "profiles", "--json");

        Assert.Equal((1, string.Empty), (result.ExitCode, result.Output));
        Assert.Contains("broken.json", result.Error);
    }

    /// <summary>Checks the help of the command at <paramref name="path"/> and of each command under it, and returns their paths.</summary>
    private static List<string[]> HelpFor(string[] path)
    {
        var result = CliRunner.Run([.. path, "--help"]);
        var name = path.Length == 0 ? "fonti" : $"fonti {string.Join(' ', path)}";
        Assert.True(result.ExitCode == 0, $"{name} --help ended with {result.ExitCode}: {result.Error}");
        var sections = Sections(result.Output);
        Assert.True(sections.ContainsKey("Description") && sections["Description"].Count > 0, $"{name} has no description.");

        foreach (var section in new[] { "Arguments", "Options", "Commands" })
        {
            foreach (var entry in sections.GetValueOrDefault(section, []))
            {
                Assert.True(Entry().Match(entry) is { Success: true } match && match.Groups["text"].Value.Length > 0,
                    $"In {name} --help, '{entry.Trim()}' has no description.");
            }
        }

        List<string[]> found = path.Length == 0 ? [] : [path];
        foreach (var entry in sections.GetValueOrDefault("Commands", []))
        {
            found.AddRange(HelpFor([.. path, entry.Trim().Split(' ')[0]]));
        }

        return found;
    }

    /// <summary>The lines of each section of the help, with continuation lines left out.</summary>
    private static Dictionary<string, List<string>> Sections(string help)
    {
        var sections = new Dictionary<string, List<string>>();
        List<string>? current = null;
        foreach (var line in help.Split('\n').Select(l => l.TrimEnd('\r')))
        {
            if (Regex.IsMatch(line, "^[A-Z][a-z]+:$"))
            {
                current = sections[line.TrimEnd(':')] = [];
            }
            else if (current is not null && Regex.IsMatch(line, "^  \\S"))
            {
                current.Add(line);
            }
        }

        return sections;
    }

    [GeneratedRegex("^  (?<name>\\S.*?)\\s{2,}(?<text>\\S.*)$")]
    private static partial Regex Entry();

    private sealed class PathComparer : IEqualityComparer<string[]>
    {
        public bool Equals(string[]? x, string[]? y) => x is not null && y is not null && x.SequenceEqual(y);

        public int GetHashCode(string[] obj) => string.Join(' ', obj).GetHashCode(StringComparison.Ordinal);
    }
}
