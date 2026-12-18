using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fonti.Application.Runs;
using Fonti.Domain.Runs;
using Fonti.Infrastructure.DataFolders;

namespace Fonti.Infrastructure.Logging;

/// <summary>
/// Reads a run's lines from the daily JSON log files, which FontiLog writes with each line's RunId
/// and masks on the way out (L2-036, L2-031).
/// </summary>
public sealed partial class RunLogFiles(DataFolder folder, TimeProvider clock) : IRunLog
{
    public async Task<IReadOnlyList<RunLogLine>> ReadAsync(Run run, CancellationToken cancellationToken)
    {
        List<RunLogLine> lines = [];
        var first = DateOnly.FromDateTime(run.StartedAt.ToLocalTime().Date).AddDays(-1);
        var last = DateOnly.FromDateTime((run.EndedAt ?? clock.GetUtcNow()).ToLocalTime().Date).AddDays(1);
        for (var day = first; day <= last && lines.Count < IRunLog.Most; day = day.AddDays(1))
        {
            var path = Path.Combine(folder.Logs, $"fonti-{day.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.log");
            if (!File.Exists(path))
            {
                continue;
            }

            // The running Fonti writes to the file too, so it is shared.
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            while (lines.Count < IRunLog.Most && await reader.ReadLineAsync(cancellationToken) is { } text)
            {
                if (Parse(text, run.Id) is { } line)
                {
                    lines.Add(line);
                }
            }
        }

        return lines;
    }

    /// <summary>The rendered message quotes each text value, as "GET" "https://…": the run page shows them plain.</summary>
    private static string Unquoted(string message) =>
        Quoted().Replace(message, match => match.Groups[1].Value.Replace("\\\"", "\"", StringComparison.Ordinal).Replace("\\\\", "\\", StringComparison.Ordinal));

    [GeneratedRegex("\"((?:[^\"\\\\]|\\\\.)*)\"")]
    private static partial Regex Quoted();

    private static RunLogLine? Parse(string text, string runId)
    {
        if (!text.Contains(runId, StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            using var json = JsonDocument.Parse(text);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("RunId", out var id) || id.GetString() != runId
                || !root.TryGetProperty("@t", out var at) || !at.TryGetDateTimeOffset(out var time))
            {
                return null;
            }

            var level = root.TryGetProperty("@l", out var named) ? named.GetString() ?? "Information" : "Information";
            var message = root.TryGetProperty("@m", out var rendered) ? rendered.GetString() : null;
            return message is null ? null : new RunLogLine(time, level.ToLowerInvariant(), Unquoted(message));
        }
        catch (JsonException)
        {
            // A line a crash cut short.
            return null;
        }
    }
}
