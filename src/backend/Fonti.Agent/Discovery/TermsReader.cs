using Fonti.Application.Fetching;
using Fonti.Application.Sources;
using Fonti.Domain.Sources;

namespace Fonti.Agent.Discovery;

/// <summary>Has the model read terms of use. A verdict counts only with a sentence that is really in them (L2-048).</summary>
public sealed class TermsReader(ILanguageModel model, IPoliteHttpClient http) : ITermsReader
{
    private const int LongestSentence = 1_000;

    public async Task<TermsReading?> ReadAsync(Uri url, CancellationToken cancellationToken)
    {
        Page page;
        try
        {
            await using var result = await http.FetchAsync(new FetchRequest(url), cancellationToken);
            page = await PageReader.ReadAsync(result, cancellationToken);
        }
        catch (FetchException)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(page.Text))
        {
            return null;
        }

        var answer = (await model.AskAsync(Questions.ReadTerms(page), cancellationToken)).As<TermsAnswer>();
        TermsVerdict? verdict = answer?.Verdict switch
        {
            "forbids" => TermsVerdict.Forbids,
            // The part that was not read could forbid it.
            "allows" when !page.IsCut => TermsVerdict.Allows,
            "silent" when !page.IsCut => TermsVerdict.Silent,
            _ => null,
        };
        return verdict is { } found && answer!.Sentence is { Length: <= LongestSentence } sentence && page.Holds(sentence)
            ? new TermsReading(found, sentence.Trim())
            : null;
    }
}
