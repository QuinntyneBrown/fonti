using System.Text.Json;
using Fonti.Application;
using Fonti.Application.Secrets;
using Fonti.Domain.Secrets;

namespace Fonti.Infrastructure.Secrets;

/// <summary>
/// Reads a secret at the moment it is needed, from an environment variable or from .NET user
/// secrets with the ID "fonti", and masks it from then on (L2-031).
/// </summary>
public sealed class SecretResolver(Func<string, string?> environment, SecretMasker masker) : ISecretResolver
{
    /// <summary>Where `dotnet user-secrets set NAME value --id fonti` keeps its values.</summary>
    public string UserSecretsFile { get; } = OperatingSystem.IsWindows()
        ? Path.Combine(environment("APPDATA") ?? string.Empty, "Microsoft", "UserSecrets", "fonti", "secrets.json")
        : Path.Combine(environment("HOME") ?? string.Empty, ".microsoft", "usersecrets", "fonti", "secrets.json");

    public string Resolve(SecretRef secret) => TryResolve(secret) ?? throw new SetupException(
        $"{secret.Name} is not set. Set it as an environment variable, or run: dotnet user-secrets set {secret.Name} <value> --id fonti");

    public string? TryResolve(SecretRef secret)
    {
        var value = environment(secret.Name);
        if (string.IsNullOrWhiteSpace(value))
        {
            value = FromUserSecrets(secret.Name);
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        masker.Register(value);
        return value;
    }

    private string? FromUserSecrets(string name)
    {
        if (!Path.IsPathRooted(UserSecretsFile) || !File.Exists(UserSecretsFile))
        {
            return null;
        }

        try
        {
            using var file = File.OpenRead(UserSecretsFile);
            using var document = JsonDocument.Parse(file);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(name, out var value)
                && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
        catch (JsonException)
        {
            // The parser's own message may quote the file, so it is not passed on.
            throw new FontiException($"The user secrets in {UserSecretsFile} could not be read.");
        }
    }
}
