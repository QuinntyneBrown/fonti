using System.CommandLine;
using Fonti.Application;
using Fonti.Application.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti config set: changes one setting in config.json (L2-061).</summary>
internal static class ConfigSetCommand
{
    public static Command Show(CliContext context)
    {
        var command = new Command("show", "Show agent queue settings");
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var config = await scope.ServiceProvider.GetRequiredService<ISettingsStore>().LoadAsync(cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), new { config.AgentQueue, config.TuttiAddress, config.TuttiFallback },
                $"agent-queue: {config.AgentQueue}\ntutti-address: {config.TuttiAddress}\ntutti-fallback: {config.TuttiFallback}");
            return ExitCodes.Success;
        });
        return command;
    }

    public static Command Build(CliContext context)
    {
        var key = new Argument<string>("key")
        {
            Description = $"The setting's name: {string.Join(", ", Setting.All.Select(s => s.Key))}",
        };
        var value = new Argument<string>("value") { Description = "The new value" };
        var command = new Command("set", "Set a configuration value") { key, value };
        command.SetAction(async (result, cancellationToken) =>
        {
            var name = result.GetRequiredValue(key);
            var setting = Setting.Find(name) ?? throw new InvalidInputException(UnknownSetting(name));
            var text = result.GetRequiredValue(value).Trim();

            await using var scope = context.Scope();
            await scope.ServiceProvider.GetRequiredService<SetSettingHandler>().HandleAsync(setting, text, cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), new { key = setting.Key, value = text }, $"{setting.Key} is now {text}");
            return ExitCodes.Success;
        });
        return command;
    }

    private static string UnknownSetting(string name) =>
        Suggestions.Closest(name, Setting.All.Select(s => s.Key)) is { } closest
            ? $"unknown setting '{name}'. Did you mean '{closest}'?"
            : $"unknown setting '{name}'.";
}
