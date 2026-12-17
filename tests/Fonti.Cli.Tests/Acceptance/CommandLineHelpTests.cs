// Acceptance Test
// Traces to: L2-037
// Description: fonti --help lists every command with a one-line description,
// and an unknown command or option suggests the closest valid one and exits with code 2.

namespace Fonti.Cli.Tests.Acceptance;

public class CommandLineHelpTests
{
    private static readonly string[] TopLevelCommands =
    [
        "discover", "sources", "source", "approve", "reject", "retire", "adapter", "run", "schedule",
        "import", "target", "topics", "profiles", "profile", "campaign", "runs", "config", "serve",
    ];

    [Fact]
    public void Help_lists_every_command_with_a_one_line_description()
    {
        var result = CliRunner.Run("--help");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Output.Split('\n').Select(l => l.Trim()).ToArray();
        foreach (var command in TopLevelCommands)
        {
            var line = lines.FirstOrDefault(l => l.Split(' ', 2)[0] == command);
            Assert.True(line is not null, $"'{command}' is missing from fonti --help:\n{result.Output}");
            Assert.True(line.Split(' ', 2) is [_, var description] && description.Trim().Length > 0,
                $"'{command}' has no description in fonti --help");
        }
    }

    [Fact]
    public void Command_help_lists_its_subcommands_with_a_one_line_description()
    {
        var result = CliRunner.Run("campaign", "--help");

        Assert.Equal(0, result.ExitCode);
        foreach (var subcommand in new[] { "start", "stop", "resume", "status" })
        {
            Assert.Matches($@"(?m)^\s+{subcommand}\s+\S.*$", result.Output);
        }
    }

    [Theory]
    [InlineData("srouces", "sources")]
    [InlineData("sorce", "source")]
    [InlineData("campain", "campaign")]
    [InlineData("profiels", "profiles")]
    public void Unknown_command_suggests_the_closest_command_and_exits_with_2(string typed, string closest)
    {
        var result = CliRunner.Run(typed);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains($"Did you mean '{closest}'?", result.Error);
    }

    [Fact]
    public void Unknown_command_like_no_other_gets_no_suggestion()
    {
        var result = CliRunner.Run("xyzzy");

        Assert.Equal(2, result.ExitCode);
        Assert.DoesNotContain("Did you mean", result.Error);
    }

    [Fact]
    public void Unknown_subcommand_suggests_the_closest_subcommand_and_exits_with_2()
    {
        var result = CliRunner.Run("campaign", "strat");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Did you mean 'start'?", result.Error);
    }

    [Fact]
    public void Unknown_option_suggests_the_closest_option_and_exits_with_2()
    {
        var result = CliRunner.Run("sources", "--topci", "gta-pregnancy-early-years");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Did you mean '--topic'?", result.Error);
    }
}
