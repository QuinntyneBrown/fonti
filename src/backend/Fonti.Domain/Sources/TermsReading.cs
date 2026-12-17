namespace Fonti.Domain.Sources;

/// <summary>What the agent made of a source's terms of use.</summary>
/// <param name="Sentence">The sentence of the terms that the verdict is based on (L2-048).</param>
public sealed record TermsReading(TermsVerdict Verdict, string Sentence);
