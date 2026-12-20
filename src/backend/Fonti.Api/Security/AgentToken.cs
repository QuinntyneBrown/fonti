using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Hosting;

namespace Fonti.Api.Security;

/// <summary>
/// The secret that lets fonti agent, and nothing else, take and report jobs (L2-094): 32 random bytes
/// in agent-token in the data folder, readable by the owner only, made by the first fonti serve and kept.
/// </summary>
public sealed class AgentToken(WebOptions options) : IHostedService
{
    public const string Header = "X-Fonti-Agent";

    private string? value;

    public string File => Path.Combine(options.Home, "agent-token");

    public string Value => value ??= Ensure();

    public bool Accepts(string? token) =>
        token is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(Value));

    /// <summary>Makes the file before the first request, so the agent finds it as soon as fonti serve answers.</summary>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _ = Value;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private string Ensure()
    {
        if (System.IO.File.Exists(File) && System.IO.File.ReadAllText(File).Trim() is { Length: > 0 } kept)
        {
            return kept;
        }

        Directory.CreateDirectory(options.Home);
        var made = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var next = File + ".new";
        System.IO.File.WriteAllText(next, made + Environment.NewLine);
        if (!OperatingSystem.IsWindows())
        {
            System.IO.File.SetUnixFileMode(next, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        System.IO.File.Move(next, File, overwrite: true);
        return made;
    }
}
