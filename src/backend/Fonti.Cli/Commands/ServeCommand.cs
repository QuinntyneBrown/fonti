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
        var serve = new Command("serve", "Start the local web interface and the worker for campaigns and scheduled jobs") { port, host, noOpen };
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
            var options = new WebOptions(
                Loopback(result.GetRequiredValue(host))!, result.GetValue(port), WebRoot(), Version(), context.Get<DataFolder>().Logs,
                context.Get<DataFolder>().Root);
            await using var app = FontiWeb.Build(options, services => context.Register(services, more =>
            {
                more.AddFontiWorker();
                more.TryAddSingleton<IBrowser, DefaultBrowser>();

                // The command, not the host, answers Ctrl+C.
                more.AddSingleton<IHostLifetime, CommandLifetime>();
            }));

            try
            {
                await app.StartAsync(cancellationToken);
            }
            catch (Exception problem) when (problem is AddressInUseException || problem.InnerException is AddressInUseException)
            {
                context.WriteError($"fonti: Port {options.Port} is in use.");
                return ExitCodes.Failure;
            }

            var link = new Uri(options.BaseAddress, $"sign-in?token={app.Services.GetRequiredService<WebSession>().SignInToken}");
            var json = result.GetValue(CommandTree.Json);
            var address = options.BaseAddress.GetLeftPart(UriPartial.Authority);
            context.Write(json, new { address, signIn = link.AbsoluteUri }, $"""
                Fonti is running at {address}
                Open this link to sign in: {link}
                It works once. Stop Fonti with Ctrl+C.
                """);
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
