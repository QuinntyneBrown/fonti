using System.Text.Json;
using Fonti.Application.Agents;
using Fonti.Infrastructure.DataFolders;

namespace Fonti.Infrastructure.Agents;

/// <summary>
/// agent-heartbeat.json in the data folder: the agent's last heartbeat, which fonti serve hears and
/// writes, so that a command in a terminal can tell whether the agent is online (L2-092, L2-096).
/// </summary>
public sealed class FileAgentHeartbeatStore(DataFolder folder) : IAgentHeartbeatStore
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web);

    private string File => Path.Combine(folder.Root, "agent-heartbeat.json");

    public void Save(AgentReport report, DateTimeOffset at)
    {
        try
        {
            Directory.CreateDirectory(folder.Root);
            var next = File + ".new";
            System.IO.File.WriteAllText(next, JsonSerializer.Serialize(new Beat(report, at), Format));
            System.IO.File.Move(next, File, overwrite: true);
        }
        catch (IOException)
        {
            // The next heartbeat, 10 seconds on, writes it again.
        }
    }

    public (AgentReport Report, DateTimeOffset At)? Load()
    {
        try
        {
            return System.IO.File.Exists(File) && JsonSerializer.Deserialize<Beat>(System.IO.File.ReadAllText(File), Format) is { Report: not null } beat
                ? (beat.Report, beat.At)
                : null;
        }
        catch (Exception problem) when (problem is IOException or JsonException)
        {
            return null;
        }
    }

    private sealed record Beat(AgentReport? Report, DateTimeOffset At);
}
