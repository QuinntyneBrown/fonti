using System.Text.Json;
using Fonti.Domain.Agents;

namespace Fonti.Application.Agents;

public sealed record TuttiHealth(string Status, string? ClientId = null);

public interface ITuttiClient
{
    Task<TuttiHealth> ProbeAsync(string address, CancellationToken cancellationToken);
    IAsyncEnumerable<TuttiEvent> FollowAsync(TuttiDelivery route, CancellationToken cancellationToken);
    bool Verify(TuttiDelivery route, string signature, byte[] body, DateTimeOffset now);
    bool ValidOutput(string? schema, JsonElement output);
    Task<Guid> SubmitAsync(AgentJob job, CancellationToken cancellationToken);
}

public sealed record TuttiEvent(string? Cursor, JsonElement Data);
