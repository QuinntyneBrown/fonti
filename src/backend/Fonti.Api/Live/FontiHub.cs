using Microsoft.AspNetCore.SignalR;

namespace Fonti.Api.Live;

/// <summary>
/// The one live connection, at /api/hub over WebSockets (L2-091). A page that RequestGuard let in is
/// told what changed ("changed" with "source", "job" or "campaign"), each agent job's status ("job")
/// and that fonti serve is stopping ("stopping"). A page sends nothing.
/// </summary>
public sealed class FontiHub : Hub
{
    public const string Path = "/api/hub";

    public const string Pages = "pages";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, Pages);
        await base.OnConnectedAsync();
    }
}
