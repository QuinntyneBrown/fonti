using Fonti.Cli;

namespace Fonti.Cli.Tests.Acceptance;

/// <summary>Runs the fonti command in process and captures its streams and exit code.</summary>
internal static class CliRunner
{
    /// <summary>Runs a command that must not reach the data folder, such as help or invalid input.</summary>
    public static CliResult Run(params string[] args)
    {
        using var home = new TemporaryHome();
        return Run(home, args);
    }

    public static CliResult Run(TemporaryHome home, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var exitCode = FontiCli.RunAsync(args, output, error, home.Variable, home.Catalog.Replace).GetAwaiter().GetResult();
        return new CliResult(exitCode, output.ToString(), error.ToString());
    }
}

internal sealed record CliResult(int ExitCode, string Output, string Error);
