using System.Security.Cryptography;
using System.Text;
using Fonti.Domain.Agents;

namespace Fonti.Application.Agents;

/// <summary>The tools a job may use (L2-093).</summary>
public static class AgentTools
{
    public const string None = "";

    public const string WebSearch = "WebSearch";
}

/// <summary>A question for the agent, before it is a job.</summary>
public sealed record AgentRequest(AgentJobKind Kind, string Instructions, string Data, string? Schema, string Tools)
{
    /// <summary>What a search job answers: every result its searches returned.</summary>
    public const string SearchSchema = """
        {"type":"object","properties":{"hits":{"type":"array","items":{"type":"object","properties":{"url":{"type":"string"},"title":{"type":"string"}},"required":["url","title"],"additionalProperties":false}}},"required":["hits"],"additionalProperties":false}
        """;

    /// <summary>Finds the same question asked again.</summary>
    public string Hash()
    {
        var text = string.Join('\u001f', Kind.ToString(), Instructions, Data, Schema ?? string.Empty, Tools);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
