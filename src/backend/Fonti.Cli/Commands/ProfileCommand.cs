using System.CommandLine;
using System.Globalization;
using Fonti.Application.Profiles;
using Fonti.Domain.Profiles;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti profile: shows one topic profile, or turns its automatic approval on or off (L2-048).</summary>
internal static class ProfileCommand
{
    public static Command Build(CliContext context)
    {
        var id = new Argument<string>("profile-id") { Description = "The profile's ID" };
        var autoApprove = new Option<string>("--auto-approve") { Description = "Whether sources that pass every rule are approved without you: on or off" };
        autoApprove.AcceptOnlyFromAmong("on", "off");
        var command = new Command("profile", "Show one topic profile, or change its automatic approval") { id, autoApprove };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var profiles = scope.ServiceProvider.GetRequiredService<IProfileStore>();
            var isJson = result.GetValue(CommandTree.Json);
            if (result.GetValue(autoApprove) is { } choice)
            {
                await profiles.SetAutoApproveAsync(result.GetRequiredValue(id), choice == "on", cancellationToken);
                context.Write(isJson, new { id = result.GetRequiredValue(id), autoApprove = choice == "on" }, $"Automatic approval is {choice}.");
                return ExitCodes.Success;
            }

            var profile = await profiles.LoadAsync(result.GetRequiredValue(id), cancellationToken);
            context.Write(isJson, View(profile), Text(profile));
            return ExitCodes.Success;
        });
        return command;
    }

    private static object View(Profile profile) => new
    {
        id = profile.Id,
        name = profile.Name,
        description = profile.Description,
        area = profile.Area,
        audience = profile.Audience,
        lifeStages = profile.LifeStages,
        categories = profile.Categories,
        excludedPhrases = profile.ExcludedPhrases,
        oldestAge = profile.OldestAge,
        timeZone = profile.TimeZone,
        autoApprove = profile.AutoApprove,
    };

    private static string Text(Profile profile)
    {
        (string Label, string Value)[] details =
        [
            ("Description", profile.Description),
            ("Area", $"{profile.Area.Name}, {profile.Area.Municipalities.Count.ToString(CultureInfo.InvariantCulture)} municipalities"),
            ("Audience", profile.Audience),
            ("Leaves out", string.Join(", ", profile.ExcludedPhrases)),
            ("Ages", profile.OldestAge is { } oldest ? $"Events whose ages start at {oldest} or younger" : "Any"),
            ("Time zone", profile.TimeZone),
            ("Automatic approval", profile.AutoApprove ? "On" : "Off"),
        ];
        return string.Join(Environment.NewLine,
        [
            $"{profile.Id}  {TextTable.OneLine(profile.Name)}", string.Empty,
            .. details.Select(d => $"{d.Label,-20}{TextTable.OneLine(d.Value)}"), string.Empty,
            "Categories", .. profile.Categories.Select(c => $"  {TextTable.OneLine(c.Name)}"),
        ]);
    }
}
