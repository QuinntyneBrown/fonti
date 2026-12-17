using System.Text.RegularExpressions;
using Fonti.Application.Settings;
using Fonti.Domain.Secrets;

namespace Fonti.Application.Imports;

public sealed record AddTarget(string Name, string? Kind, string? Path, string? ConnectionEnv);

/// <summary>fonti target add: saves an import target in the settings (L2-022).</summary>
public sealed partial class AddTargetHandler(ISettingsStore settings)
{
    public async Task<ImportTarget> HandleAsync(AddTarget command, CancellationToken cancellationToken)
    {
        if (!Name().IsMatch(command.Name))
        {
            throw new InvalidInputException("A target's name has lowercase letters, digits and hyphens, such as local.");
        }

        var kind = command.Kind?.Trim().ToLowerInvariant();
        if (kind is null || !ImportTarget.Kinds.Contains(kind))
        {
            throw new InvalidInputException("--kind is sqlite, postgres or sqlserver.");
        }

        ImportTarget target;
        if (kind == ImportTarget.Sqlite)
        {
            if (string.IsNullOrWhiteSpace(command.Path))
            {
                throw new InvalidInputException("A SQLite target needs --path, the database file.");
            }

            target = new ImportTarget(command.Name, kind, Path: System.IO.Path.GetFullPath(command.Path));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(command.ConnectionEnv))
            {
                throw new InvalidInputException(
                    $"A {kind} target needs --connection-env, the name of the environment variable that holds its connection string.");
            }

            if (!SecretRef.IsName(command.ConnectionEnv))
            {
                throw new InvalidInputException(SecretRef.Rule);
            }

            target = new ImportTarget(command.Name, kind, ConnectionEnv: command.ConnectionEnv);
        }

        var saved = await settings.LoadAsync(cancellationToken);
        if (saved.Targets.Any(t => t.Name == target.Name))
        {
            throw new InvalidInputException($"An import target named {target.Name} already exists.");
        }

        await settings.SaveAsync(saved with { Targets = [.. saved.Targets, target] }, cancellationToken);
        return target;
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,39}$")]
    private static partial Regex Name();
}
