using Fonti.Application.Agents;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Agent;

/// <summary>fonti serve's hub over WebSockets, with the agent token in X-Fonti-Agent (L2-091, L2-094).</summary>
internal sealed class SignalRAgentHub : IAgentHub
{
    public const string TokenHeader = "X-Fonti-Agent";

    private readonly HubConnection connection;

    public SignalRAgentHub(Uri address, string token)
    {
        connection = new HubConnectionBuilder()
            .WithUrl(address, options =>
            {
                options.SkipNegotiation = true;
                options.Transports = HttpTransportType.WebSockets;
                options.Headers[TokenHeader] = token;
            })
            .AddJsonProtocol(json => json.PayloadSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase)))
            .WithAutomaticReconnect(new Forever())
            .Build();
        connection.On("jobAvailable", () => JobAvailable?.Invoke());
        connection.Reconnected += _ =>
        {
            // A job queued while the connection was down is taken now.
            JobAvailable?.Invoke();
            return Task.CompletedTask;
        };
    }

    public event Action? JobAvailable;

    /// <summary>Connects, trying again every 5 seconds until fonti serve answers.</summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                await connection.StartAsync(cancellationToken);
                return;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(AgentLoop.LookEvery, cancellationToken);
            }
        }
    }

    public Task<AgentWork?> ClaimNextAsync(CancellationToken cancellationToken) =>
        connection.InvokeAsync<AgentWork?>("ClaimNext", cancellationToken);

    public Task CompleteAsync(string id, string json, long tokens, CancellationToken cancellationToken) =>
        connection.InvokeAsync("Complete", id, json, tokens, cancellationToken);

    public Task FailAsync(string id, string reason, CancellationToken cancellationToken) =>
        connection.InvokeAsync("Fail", id, reason, cancellationToken);

    public Task HeartbeatAsync(AgentReport report, CancellationToken cancellationToken) =>
        connection.InvokeAsync("Heartbeat", report, cancellationToken);

    public ValueTask DisposeAsync() => connection.DisposeAsync();

    /// <summary>fonti serve restarts with every deploy: the agent waits for it however long it takes.</summary>
    private sealed class Forever : IRetryPolicy
    {
        public TimeSpan? NextRetryDelay(RetryContext retryContext) =>
            retryContext.PreviousRetryCount < 5 ? TimeSpan.FromSeconds(1) : AgentLoop.LookEvery;
    }
}

internal sealed class SignalRAgentHubFactory : IAgentHubFactory
{
    public IAgentHub Create(Uri address, string token) => new SignalRAgentHub(address, token);
}
