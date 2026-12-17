using System.CommandLine;
using System.CommandLine.Parsing;
using Fonti.Application;

namespace Fonti.Cli;

/// <summary>Parses the arguments, reports invalid input with exit code 2 and runs the command (L2-037).</summary>
public static class FontiCli
{
    public static async Task<int> RunAsync(
        string[] args, TextWriter output, TextWriter error, Func<string, string?> environment, CancellationToken cancellationToken = default)
    {
        await using var context = new CliContext(output, environment);
        var result = CommandTree.Build(context).Parse(args);

        if (result.Errors.Count > 0 && !AsksForHelp(result))
        {
            ReportInvalidInput(result, error);
            return ExitCodes.InvalidInput;
        }

        try
        {
            // Help and --version have actions of their own, and need no catalog.
            if (ReferenceEquals(result.Action, result.CommandResult.Command.Action))
            {
                await context.PrepareAsync(cancellationToken);
            }

            return await result.InvokeAsync(
                new InvocationConfiguration { Output = output, Error = error, EnableDefaultExceptionHandler = false },
                cancellationToken);
        }
        catch (InvalidInputException problem)
        {
            error.WriteLine($"fonti: {problem.Message}");
            return ExitCodes.InvalidInput;
        }
        catch (Exception problem) when (problem is FontiException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"fonti: {problem.Message}");
            return ExitCodes.Failure;
        }
    }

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
