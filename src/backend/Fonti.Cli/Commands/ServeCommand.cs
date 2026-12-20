using System.CommandLine;
using System.Net;
using System.Reflection;
using Fonti.Api;
using Fonti.Api.Security;
using Fonti.Infrastructure.DataFolders;
using Fonti.Worker;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Fonti.Cli.Commands;

/// <summary>
/// fonti serve: the local web interface and the worker for campaigns and scheduled jobs, in one
/// process, on a loopback address only (L2-051, L2-027).
/// </summary>
internal static class ServeCommand
{
    public static Command Build(CliContext context)
    {
        var port = new Option<int>("--port") { Description = "The port to listen on", DefaultValueFactory = _ => WebOptions.DefaultPort };
        var host = new Option<string>("--host") { Description = "The loopback address to listen on: 127.0.0.1, localhost or ::1", DefaultValueFactory = _ => "127.0.0.1" };
        var noOpen = new Option<bool>("--no-open") { Description = "Print the sign-in link without opening the browser" };
        var name = new Option<string?>("--name")
        {
            Description = "Also answer to this name, which the hosts file points at this computer, such as www.fonti.com. "
                + "Add a port, as in www.fonti.com:80, when that port is forwarded to Fonti's",
        };
        var linkFile = new Option<string?>("--link-file")
        {
            Description = "Keep a sign-in link in this file: a new one each time one is used, for a Fonti that starts with the computer",
        };
        var https = new Option<string?>("--https")
        {
            Description = "With --name, answer to the name with HTTPS on this port, such as 443, with a certificate Fonti makes for it. "
                + "Add the port in the address, as in 4591:443, when that port is forwarded to Fonti's",
        };
        var serve = new Command("serve", "Start the local web interface and the worker for campaigns and scheduled jobs") { port, host, noOpen, name, https, linkFile };
        https.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<string?>() is not { } given)
            {
                return;
            }

            if (Ports(given) is null)
            {
                result.AddError("The HTTPS port must be from 1 to 65535, and may be followed by the port in the address, as in 4591:443.");
            }
            else if (result.Parent is System.CommandLine.Parsing.CommandResult command && command.GetValue(name) is null)
            {
                result.AddError("--https needs --name: the certificate is for that name.");
            }
        });
        name.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<string?>() is { } given && Name(given) is null)
            {
                result.AddError("The name must be a host name with a dot, such as www.fonti.com, and may end with a port.");
            }
        });
        port.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<int>() is < 1 or > 65535)
            {
                result.AddError("The port must be from 1 to 65535.");
            }
        });
        host.Validators.Add(result =>
        {
            if (Loopback(result.GetValueOrDefault<string>()) is null)
            {
                result.AddError("Fonti listens only on this computer. Use 127.0.0.1, localhost or ::1.");
            }
        });

        serve.SetAction(async (result, cancellationToken) =>
        {
            var named = result.GetValue(name) is { } given ? Name(given) : null;
            var secure = result.GetValue(https) is { } ports ? Ports(ports) : null;
            var folder = context.Get<DataFolder>();
            using var certificate = secure is null ? null : NameCertificate.Ensure(folder.Certificates, named!.Value.Host, context.Get<TimeProvider>().GetUtcNow());
            var options = new WebOptions(
                Loopback(result.GetRequiredValue(host))!, result.GetValue(port), WebRoot(), Version(), folder.Logs,
                folder.Root, named?.Host, named?.Port, secure?.Listens, secure?.Address, certificate);
            await using var app = FontiWeb.Build(options, services => context.Register(services, more =>
            {
                more.AddFontiWorker();
                more.TryAddSingleton<IBrowser, DefaultBrowser>();

                // The command, not the host, answers Ctrl+C.
                more.AddSingleton<IHostLifetime, CommandLifetime>();
            }));

            var sessions = app.Services.GetRequiredService<WebSession>();
            Uri Link(string token) => new(options.BaseAddress, $"sign-in?token={token}");
            var link = Link(sessions.SignInToken);
            var kept = result.GetValue(linkFile) is { } file ? Path.GetFullPath(file) : null;
            if (kept is not null)
            {
                // Before the server answers, so that whoever finds it answering finds the link.
                sessions.Renew(token => Keep(kept, Link(token)));

                // A Fonti with no terminal is restarted by each deploy: its browsers stay signed in.
                sessions.Keep(Path.Combine(folder.Root, "sessions"));
            }

            try
            {
                await app.StartAsync(cancellationToken);
            }
            catch (Exception problem) when (problem is AddressInUseException || problem.InnerException is AddressInUseException)
            {
                if (kept is not null)
                {
                    File.Delete(kept);
                }

                context.WriteError($"fonti: Port {options.Port} is in use.");
                return ExitCodes.Failure;
            }
            var json = result.GetValue(CommandTree.Json);
            var address = options.BaseAddress.GetLeftPart(UriPartial.Authority);
            context.Write(json, new { address, signIn = link.AbsoluteUri }, $"""
                Fonti is running at {address}
                Open this link to sign in: {link}
                It works once. Stop Fonti with Ctrl+C.
                """);
            if (certificate is not null)
            {
                context.WriteMessage(json, $"Its certificate is {NameCertificate.PublicFile(folder.Certificates, options.Name!)}: a browser accepts it once this computer trusts it, which scripts/install.mjs sees to.");
            }

            if (options.Root is null)
            {
                context.WriteError("fonti: The web interface is not built, so only the API answers. Run npm run build in src/frontend.");
            }

            if (!result.GetValue(noOpen))
            {
                app.Services.GetRequiredService<IBrowser>().Open(link);
            }

            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Ctrl+C: jobs stop and campaigns pause at a checkpoint, within 30 seconds (L2-051).
            }

            context.WriteMessage(json, "Stopping. Jobs stop and campaigns pause at their checkpoint…");
            await app.StopAsync(CancellationToken.None);
            if (kept is not null)
            {
                // The link stopped working with the server.
                File.Delete(kept);
            }
            context.WriteMessage(json, "Stopped.");
            return ExitCodes.Success;
        });
        return serve;
    }

    /// <summary>The address to listen on, if it is a loopback address; otherwise null.</summary>
    private static string? Loopback(string? host) => host switch
    {
        null => null,
        _ when host.Equals("localhost", StringComparison.OrdinalIgnoreCase) => "127.0.0.1",
        _ when IPAddress.TryParse(host.Trim('[', ']'), out var address) && IPAddress.IsLoopback(address) => address.ToString(),
        _ => null,
    };

    /// <summary>The name and the port given after it, if it is a host name with a dot and not an address; otherwise null.</summary>
    private static (string Host, int? Port)? Name(string given)
    {
        var parts = given.Split(':');
        if (parts.Length > 2 || !parts[0].Contains('.') || parts[0].Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-'))
            || Uri.CheckHostName(parts[0]) != UriHostNameType.Dns)
        {
            return null;
        }

        if (parts.Length == 1)
        {
            return (parts[0], null);
        }

        return int.TryParse(parts[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var port) && port is >= 1 and <= 65535
            ? (parts[0], port)
            : null;
    }

    /// <summary>The port to listen on with HTTPS and the port in the address, if one follows it; otherwise null.</summary>
    private static (int Listens, int? Address)? Ports(string given)
    {
        var parts = given.Split(':');
        var ports = parts.Select(part => int.TryParse(part, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var port) && port is >= 1 and <= 65535 ? port : 0).ToArray();
        return ports.Length is 1 or 2 && ports.All(port => port > 0) ? (ports[0], ports.Length == 2 ? ports[1] : null) : null;
    }

    /// <summary>Writes the link where only the owner reads it, whole or not at all.</summary>
    private static void Keep(string file, Uri link)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var next = file + ".new";
        File.WriteAllText(next, link.AbsoluteUri + Environment.NewLine);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(next, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        File.Move(next, file, overwrite: true);
    }

    /// <summary>The built interface beside the fonti command, or none when it was not built.</summary>
    private static string? WebRoot()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        return File.Exists(Path.Combine(root, "index.html")) ? root : null;
    }

    private static string Version() =>
        typeof(ServeCommand).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    private sealed class CommandLifetime : IHostLifetime
    {
        public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
