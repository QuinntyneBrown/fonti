using Fonti.Application.Campaigns;

namespace Fonti.Api.Tests.Acceptance;

/// <summary>Records each campaign fonti serve is asked to run, and runs none.</summary>
internal sealed class FakeCampaignRunner : ICampaignRunner
{
    public List<string> Started { get; } = [];

    public bool IsRunning(string id) => false;

    public bool Start(string id, bool resume, CancellationToken cancellationToken)
    {
        Started.Add(id);
        return true;
    }

    public Task IdleAsync() => Task.CompletedTask;
}
