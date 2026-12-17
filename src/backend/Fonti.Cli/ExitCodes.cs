namespace Fonti.Cli;

/// <summary>The exit codes every fonti command ends with (L2-037).</summary>
public static class ExitCodes
{
    public const int Success = 0;
    public const int Failure = 1;
    public const int InvalidInput = 2;
    public const int PartialBatch = 3;
}
