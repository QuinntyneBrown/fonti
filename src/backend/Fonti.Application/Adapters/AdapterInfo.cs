using Fonti.Domain.Sources;

namespace Fonti.Application.Adapters;

/// <summary>What an adapter says about itself (L2-011).</summary>
/// <param name="RequiredConfig">The names of the settings it needs from the source's mapping.</param>
public sealed record AdapterInfo(string Id, string Version, IReadOnlyList<SourceType> Types, IReadOnlyList<string> RequiredConfig);

/// <summary>An adapter could not read its source. The message says why, in the owner's words.</summary>
public sealed class AdapterException(string message, Exception? cause = null) : FontiException(message, cause);
