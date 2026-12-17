using System.CommandLine;
using System.Globalization;
using Fonti.Application.Profiles;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti profiles: lists the topic profiles (L2-038).</summary>
internal static class ProfilesCommand
{
    private static readonly string[] Headings = ["ID", "NAME", "SOURCES", "LAST CAMPAIGN"];

    public static Command Build(CliContext context)
    {
        var command = new Command("profiles", "List the topic profiles");
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var profiles = await scope.ServiceProvider.GetRequiredService<ListProfilesHandler>().HandleAsync(cancellationToken);

            // No campaign can have run yet: they arrive with slice 19.
            context.Write(
                result.GetValue(CommandTree.Json),
                profiles.Select(p => new { id = p.Profile.Id, name = p.Profile.Name, sources = p.Sources, lastCampaign = (string?)null }),
                TextTable.Format(Headings, profiles.Select(p => (new[]
                {
                    p.Profile.Id, p.Profile.Name, p.Sources.ToString(CultureInfo.InvariantCulture), "None yet",
                }, (string?)null))));
            return ExitCodes.Success;
        });
        return command;
    }
}
