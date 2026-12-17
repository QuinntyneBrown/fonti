using Fonti.Domain.Sources;

namespace Fonti.Agent.Discovery;

/// <summary>What was read from an address, as text the model can judge.</summary>
/// <param name="Url">The address that answered, after any redirects.</param>
/// <param name="Type">What the content itself shows it to be.</param>
/// <param name="Text">Empty if the content is not text.</param>
/// <param name="IsCut">Whether there was more text than is kept.</param>
public sealed record Page(Uri Url, SourceType Type, string Text, bool IsCut);
