namespace Fonti.Domain.Sources;

/// <summary>One line of a source's troubleshooting log: what the owner noticed or tried (L2-072).</summary>
public sealed record TroubleshootingEntry(DateTimeOffset At, string Text);
