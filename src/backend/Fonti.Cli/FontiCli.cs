using System.CommandLine;
using System.CommandLine.Parsing;
using Fonti.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Fonti.Cli;

/// <summary>Parses the arguments, reports invalid input with exit code 2 and runs the command (L2-037).</summary>
public static partial class FontiCli
{
    /// <param name="replace">Replaces registered services. Tests use it to run without a database or a network.</param>
    public static async Task<int> RunAsync(
        string[] args, TextWriter output, TextWriter error, Func<string, string?> environment,
        Action<IServiceCollection>? replace = null, CancellationToken cancellationToken = default)
    {
        await using var context = new CliContext(output, error, environment, replace);
        var result = CommandTree.Build(context).Parse(args);

        if (result.Errors.Count > 0 && !AsksForHelp(result))
        {
            ReportInvalidInput(result, error);
            return ExitCodes.InvalidInput;
        }

        var configuration = new InvocationConfiguration { Output = output, Error = error, EnableDefaultExceptionHandler = false };

        // Help and --version have actions of their own, and need no catalog.
        if (!ReferenceEquals(result.Action, result.CommandResult.Command.Action))
        {
            return await result.InvokeAsync(configuration, cancellationToken);
        }

        try
        {
            await context.PrepareAsync(result.GetValue(CommandTree.Verbose), cancellationToken);
        }
        catch (Exception problem) when (IsExpected(problem))
        {
            context.WriteError($"fonti: {problem.Message}");
            return ExitCodes.Failure;
        }

        return await InvokeAsync(context, result, configuration, cancellationToken);
    }

    /// <summary>Runs the command, logs how it ended and turns a problem into a message and an exit code.</summary>
    private static async Task<int> InvokeAsync(
        CliContext context, ParseResult result, InvocationConfiguration configuration, CancellationToken cancellationToken)
    {
        var log = context.Log("Fonti.Cli");
        var command = CommandPath(result.CommandResult.Command).Trim();
        var exitCode = ExitCodes.Failure;
        try
        {
            exitCode = await result.InvokeAsync(configuration, cancellationToken);
        }
        catch (InvalidInputException problem)
        {
            context.WriteError($"fonti: {problem.Message}");
            exitCode = ExitCodes.InvalidInput;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Ctrl+C: the command cleaned up as it stopped (L2-034).
            context.WriteError("fonti: Stopped.");
            exitCode = ExitCodes.Failure;
        }
        catch (Exception problem)
        {
            CommandFailed(log, command, problem);
            if (!IsExpected(problem))
            {
                throw;
            }

            context.WriteError($"fonti: {problem.Message}");
        }
        finally
        {
            CommandEnded(log, command, exitCode);
        }

        return exitCode;
    }

    /// <summary>A problem with a message the owner can act on, rather than a fault in Fonti.</summary>
    private static bool IsExpected(Exception problem) => problem is FontiException or IOException or UnauthorizedAccessException;

    // The arguments are left out, because one of them may be a secret.
    [LoggerMessage(LogLevel.Information, "fonti {Command} ended with exit code {ExitCode}")]
    private static partial void CommandEnded(ILogger log, string command, int exitCode);

    [LoggerMessage(LogLevel.Error, "fonti {Command} failed")]
    private static partial void CommandFailed(ILogger log, string command, Exception problem);

    private static bool AsksForHelp(ParseResult result) =>
        result.Tokens.Any(t => t.Type == TokenType.Option && t.Value is "--help" or "-h" or "-?");

    private static void ReportInvalidInput(ParseResult result, TextWriter error)
    {
        var command = result.CommandResult.Command;
        var unknown = result.UnmatchedTokens.FirstOrDefault();

        if (unknown is null)
        {
            foreach (var parseError in result.Errors)
            {
                error.WriteLine($"fonti: {parseError.Message}");
            }
        }
        else if (unknown.StartsWith('-'))
        {
            var options = command.Options.Concat(GlobalOptions(command)).SelectMany(o => o.Aliases.Prepend(o.Name));
            Report(error, $"unknown option '{unknown}'.", Suggestions.Closest(unknown, options));
        }
        else if (command.Subcommands.Count > 0)
        {
            var names = command.Subcommands.Where(c => !c.Hidden).Select(c => c.Name);
            Report(error, $"unknown command '{unknown}'.", Suggestions.Closest(unknown, names));
        }
        else
        {
            error.WriteLine($"fonti: unexpected argument '{unknown}'.");
        }

        error.WriteLine($"Run 'fonti {CommandPath(command)}--help' to see what it accepts.");
    }

    private static void Report(TextWriter error, string problem, string? suggestion)
    {
        error.WriteLine(suggestion is null ? $"fonti: {problem}" : $"fonti: {problem} Did you mean '{suggestion}'?");
    }

    private static IEnumerable<Option> GlobalOptions(Command command) =>
        command.Parents.OfType<Command>().SelectMany(p => p.Options.Where(o => o.Recursive).Concat(GlobalOptions(p)));

    private static string CommandPath(Command command)
    {
        var names = new List<string>();
        for (Command? c = command; c is not null and not RootCommand; c = c.Parents.OfType<Command>().FirstOrDefault())
        {
            names.Insert(0, c.Name);
        }

        return names.Count == 0 ? string.Empty : string.Join(' ', names) + " ";
    }
}
