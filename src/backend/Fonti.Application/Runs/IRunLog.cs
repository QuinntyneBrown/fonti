using Fonti.Domain.Runs;

namespace Fonti.Application.Runs;

/// <summary>One line Fonti logged during a run.</summary>
/// <param name="Level">information, warning or error.</param>
public sealed record RunLogLine(DateTimeOffset At, string Level, string Message);

/// <summary>Reads a run's lines from Fonti's log files (L2-036, L2-054).</summary>
public interface IRunLog
{
    /// <summary>The most lines a run shows.</summary>
    const int Most = 500;

    /// <summary>The run's lines, oldest first, with secrets already masked.</summary>
    Task<IReadOnlyList<RunLogLine>> ReadAsync(Run run, CancellationToken cancellationToken);
}
