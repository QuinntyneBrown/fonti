using System.CommandLine;
using System.Globalization;
using Fonti.Application.Adapters;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti adapter generate, record and test (L2-013, L2-014).</summary>
internal static class AdapterCommands
{
    private const int MostProblems = 20;

    public static Command Generate(CliContext context, Argument<string> id)
    {
        var command = new Command("generate", "Have the agent write an adapter for a source that no built-in adapter fits") { id };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var generated = await scope.ServiceProvider.GetRequiredService<GenerateAdapterHandler>().HandleAsync(result.GetRequiredValue(id), cancellationToken);
            List<string> lines = generated.Registered
                ? [$"The generated adapter passed its test with {Count(generated.Items)} and is registered for {generated.Source.Id}.", $"Read its code in {generated.CodePath}"]
                : [$"The generated adapter was not registered. After {generated.Tries} tries, it still had these problems:"];
            lines.AddRange(generated.Problems.Take(MostProblems).Select(p => "  " + TextTable.OneLine(p)));
            context.Write(result.GetValue(CommandTree.Json), new
            {
                id = generated.Source.Id,
                registered = generated.Registered,
                tries = generated.Tries,
                items = generated.Items,
                code = generated.CodePath,
                problems = generated.Problems,
            }, string.Join(Environment.NewLine, lines));
            return generated.Registered ? ExitCodes.Success : ExitCodes.Failure;
        });
        return command;
    }

    public static Command Record(CliContext context, Argument<string> id)
    {
        var command = new Command("record", "Record a fixture from one live request to a source") { id };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var recorded = await scope.ServiceProvider.GetRequiredService<RecordFixtureHandler>().HandleAsync(result.GetRequiredValue(id), cancellationToken);
            var items = recorded.Fixture.Expected;
            context.Write(result.GetValue(CommandTree.Json), new
            {
                id = recorded.Source.Id,
                adapter = recorded.Adapter.Id,
                url = recorded.Fixture.Url,
                items = items.Count,
                fixture = recorded.Path,
                sample = items.Take(3),
            }, string.Join(Environment.NewLine,
            [
                $"Recorded {Count(items.Count)} from {recorded.Fixture.Url} in {recorded.Path}.",
                .. items.Take(3).Select(i => "  " + TextTable.OneLine(string.Join(" · ", new[] { i.Title ?? i.Key, i.Start, i.Venue }.Where(p => p is not null)))),
                $"Check the expected items in the fixture, then run: fonti adapter test {recorded.Source.Id}",
            ]));
            return ExitCodes.Success;
        });
        return command;
    }

    public static Command Test(CliContext context, Argument<string> id)
    {
        var command = new Command("test", "Test a source's adapter against its fixture, without the network") { id };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var test = await scope.ServiceProvider.GetRequiredService<TestAdapterHandler>().HandleAsync(result.GetRequiredValue(id), cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), new
            {
                id = test.Source.Id,
                adapter = test.Adapter.Id,
                version = test.Adapter.Version,
                passed = test.Passed,
                expected = test.Expected,
                found = test.Found,
                problems = test.Problems,
            }, Text(test));
            return test.Passed ? ExitCodes.Success : ExitCodes.Failure;
        });
        return command;
    }

    private static string Text(AdapterTest test)
    {
        if (test.Passed)
        {
            return $"Passed. The adapter found all {Count(test.Expected).Replace(" items", string.Empty, StringComparison.Ordinal)} expected items.";
        }

        List<string> lines = [$"Failed. It found {Count(test.Found)}, and {test.Expected} were expected."];
        lines.AddRange(test.Problems.Take(MostProblems).Select(p => "  " + TextTable.OneLine(p)));
        if (test.Problems.Count > MostProblems)
        {
            lines.Add($"  And {test.Problems.Count - MostProblems} more.");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string Count(int items) => items == 1 ? "1 item" : $"{items.ToString(CultureInfo.InvariantCulture)} items";
}
