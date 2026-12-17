using System.Text.RegularExpressions;

namespace Fonti.Application.Secrets;

/// <summary>Removes credentials from a response before it is saved as a fixture (L2-031).</summary>
public sealed partial class FixtureScrubber(SecretMasker masker)
{
    public IReadOnlyDictionary<string, string> Headers(IReadOnlyDictionary<string, string> headers) =>
        headers.Where(h => !CredentialHeader().IsMatch(h.Key))
            .ToDictionary(h => h.Key, h => Text(h.Value), StringComparer.OrdinalIgnoreCase);

    public string Url(Uri url) => Text(url.AbsoluteUri);

    /// <summary>Masks known secrets and removes key parameters from every address in the text, also where markup writes &amp; for &amp;.</summary>
    public string Text(string text)
    {
        var scrubbed = KeyParameter().Replace(text, match =>
            match.Groups["before"].Value == "?" && match.Groups["after"].Length > 0 ? "?" : match.Groups["after"].Value);
        return masker.Mask(scrubbed);
    }

    [GeneratedRegex(@"^(proxy-)?authorization$|cookie|api-?key|subscription-key|token|secret|password|^x-auth", RegexOptions.IgnoreCase)]
    private static partial Regex CredentialHeader();

    [GeneratedRegex(@"(?<before>[?&]|&amp;)(?:(?:key|auth|[\w.-]*(?:api[_-]?key|app[_-]?key|subscription-key|token|secret|password|signature))=[^&#\s""'<>]*(?:(?:&amp;|&)(?=(?:key|auth|[\w.-]*(?:api[_-]?key|app[_-]?key|subscription-key|token|secret|password|signature))=))?)+(?<after>(?:&amp;|&)?)", RegexOptions.IgnoreCase)]
    private static partial Regex KeyParameter();
}
