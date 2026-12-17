using System.CommandLine;
using Fonti.Application.Sources;
using Fonti.Domain;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti approve, fonti reject and fonti retire: the owner decides which sources run (L2-009).</summary>
internal static class ReviewCommands
{
    public static Command Approve(CliContext context, Argument<string> id)
    {
        var terms = new Option<string>("--terms") { Description = "What its terms of use say about automated access: allows, silent or forbids" };
        terms.AcceptOnlyFromAmong(StringComparer.OrdinalIgnoreCase, [.. EnumNames.All<TermsVerdict>()]);
        return Build(context, new Command("approve", "Approve a proposed source so that it can run") { id, terms }, "approved", (services, result, cancellationToken) =>
            services.GetRequiredService<ApproveSourceHandler>().HandleAsync(
                new ApproveSource(result.GetRequiredValue(id), result.GetValue(terms) is { } verdict ? EnumNames.Parse<TermsVerdict>(verdict.ToLowerInvariant()) : null),
                cancellationToken));
    }

    public static Command Reject(CliContext context, Argument<string> id)
    {
        var reason = new Option<string>("--reason") { Description = "Why the source is rejected (required)" };
        return Build(context, new Command("reject", "Reject a source, with a reason") { id, reason }, "rejected", (services, result, cancellationToken) =>
            services.GetRequiredService<RejectSourceHandler>().HandleAsync(
                new RejectSource(result.GetRequiredValue(id), result.GetValue(reason)), cancellationToken));
    }

    public static Command Retire(CliContext context, Argument<string> id) =>
        Build(context, new Command("retire", "Retire an approved source so that it never runs again") { id }, "retired", (services, result, cancellationToken) =>
            services.GetRequiredService<RetireSourceHandler>().HandleAsync(new RetireSource(result.GetRequiredValue(id)), cancellationToken));

    private static Command Build(
        CliContext context, Command command, string done, Func<IServiceProvider, ParseResult, CancellationToken, Task<Source>> review)
    {
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var source = await review(scope.ServiceProvider, result, cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), new { id = source.Id, state = source.State.ToString() }, $"{source.Id} is {done}.");
            return ExitCodes.Success;
        });
        return command;
    }
}
