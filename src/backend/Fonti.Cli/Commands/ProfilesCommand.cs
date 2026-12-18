using Fonti.Domain.Campaigns;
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

            context.Write(
                result.GetValue(CommandTree.Json),
                profiles.Select(p => new
                {
                    id = p.Profile.Id,
                    name = p.Profile.Name,
                    sources = p.Sources,
                    lastCampaign = p.LastCampaign is { } c ? new { id = c.Id, state = c.State.ToString().ToLowerInvariant(), ended = c.Ended } : null,
                }),
                TextTable.Format(Headings, profiles.Select(p => (new[]
                {
                    p.Profile.Id, p.Profile.Name, p.Sources.ToString(CultureInfo.InvariantCulture), LastCampaign(p.LastCampaign),
                }, (string?)null))));
            return ExitCodes.Success;
        });
        return command;
    }

    /// <summary>Such as "cmp_0003 · Running", "cmp_0002 · Stopped" or "cmp_0001 · Plan complete".</summary>
    private static string LastCampaign(Campaign? campaign) => campaign switch
    {
        null => "None yet",
        { State: CampaignState.Finished } => $"{campaign.Id} · {campaign.Ended}",
        _ => $"{campaign.Id} · {campaign.State}",
    };
}
