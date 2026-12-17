namespace Fonti.Application.Profiles;

/// <summary>Profile files that fail their checks, so that nothing runs (L2-038).</summary>
public sealed class InvalidProfileException(IReadOnlyList<InvalidProfile> profiles)
    : FontiException(string.Join(Environment.NewLine, profiles.Select(p => p.Describe())))
{
    /// <summary>The problems of every file, each starting with its JSON path.</summary>
    public IReadOnlyList<string> Problems { get; } = [.. profiles.SelectMany(p => p.Problems)];
}

public sealed record InvalidProfile(string File, IReadOnlyList<string> Problems)
{
    public string Describe() => string.Join(Environment.NewLine,
        [$"The profile {File} has {(Problems.Count == 1 ? "1 problem" : $"{Problems.Count} problems")}, so nothing was run:", .. Problems.Select(p => $"  {p}")]);
}
