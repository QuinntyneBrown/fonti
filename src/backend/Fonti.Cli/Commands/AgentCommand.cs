using System.CommandLine;
using Fonti.Application.Agents;
using Fonti.Infrastructure.DataFolders;

namespace Fonti.Cli.Commands;

/// <summary>
/// fonti agent: takes fonti serve's agent jobs and has the installed Claude Code answer them, until
/// it is stopped (L2-092). The install runs it in the owner's login session (L2-095).
/// </summary>
internal static class AgentCommand
{
    public static Command Build(CliContext context)
    {
        var server = new Option<string>("--server")
        {
            Description = "The address of fonti serve, such as https://fonti.local",
            DefaultValueFactory = _ => $"http://127.0.0.1:{Fonti.Api.WebOptions.DefaultPort}",
        };
        var timeout = new Option<int>("--timeout")
        {
            Description = "The most seconds Claude Code may take for one job",
            DefaultValueFactory = _ => (int)AgentLoop.DefaultTimeout.TotalSeconds,
        };
        timeout.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<int>() is < 1 or > 3600)
            {
                result.AddError("The timeout must be from 1 to 3600 seconds.");
            }
        });
        server.Validators.Add(result =>
        {
            if (!Uri.TryCreate(result.GetValueOrDefault<string>(), UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https"))
            {
                result.AddError("The server must be an http or https address, such as https://fonti.local.");
            }
        });
        var agent = new Command("agent", "Answer fonti serve's agent jobs with the installed Claude Code") { server, timeout };
        agent.SetAction(async (result, cancellationToken) =>
        {
            var json = result.GetValue(CommandTree.Json);
            var tokenFile = Path.Combine(context.Get<DataFolder>().Root, "agent-token");
            if (!File.Exists(tokenFile))
            {
                context.WriteError("fonti: There is no agent token. Start fonti serve first, which makes it.");
                return ExitCodes.Failure;
            }

            var token = (await File.ReadAllTextAsync(tokenFile, cancellationToken)).Trim();
            var address = new Uri(result.GetRequiredValue(server).TrimEnd('/'));
            var claude = context.Get<IAgentCliRunner>();
            var probe = await claude.ProbeAsync(cancellationToken);
            if (!probe.Found)
            {
                context.WriteError("fonti: Claude Code was not found. Install it, sign in once with claude, then start fonti agent again. Until then each job fails.");
            }

            await using var hub = context.Get<IAgentHubFactory>().Create(new Uri(address, "/api/hub"), token);
            // fonti serve may be starting, or restarting for a deploy: try again every 5 seconds, and say why once.
            string? said = null;
            while (true)
            {
                try
                {
                    await hub.StartAsync(cancellationToken);
                    break;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return ExitCodes.Success;
                }
                catch (Exception problem)
                {
                    var why = problem.GetBaseException().Message;
                    if (why != said)
                    {
                        context.WriteError($"fonti: fonti serve could not be reached at {address}: {why} Trying again every 5 seconds.");
                        said = why;
                    }

                    try
                    {
                        await Task.Delay(AgentLoop.LookEvery, context.Get<TimeProvider>(), cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        return ExitCodes.Success;
                    }
                }
            }

            context.WriteMessage(json, $"fonti agent is connected to {address.GetLeftPart(UriPartial.Authority)}" +
                (probe.Found ? $" and answers with {probe.Version} at {probe.Path}." : "."));
            await context.Get<AgentLoop>().RunAsync(hub, probe, TimeSpan.FromSeconds(result.GetValue(timeout)), cancellationToken);
            context.WriteMessage(json, "Stopped.");
            return ExitCodes.Success;
        });
        return agent;
    }
}
