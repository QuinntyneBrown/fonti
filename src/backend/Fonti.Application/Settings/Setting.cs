using System.Globalization;
using System.Net.Mail;
using Fonti.Domain.Secrets;

namespace Fonti.Application.Settings;

/// <summary>
/// One setting the owner can change: its key, how its text is read, and the rule its value must
/// meet. The same rules check a value being set and a config.json edited by hand (L2-061).
/// </summary>
public sealed class Setting
{
    private readonly Func<FontiSettings, string, FontiSettings?> apply;
    private readonly Func<FontiSettings, bool> isValid;

    private Setting(string key, string rule, Func<FontiSettings, string, FontiSettings?> apply, Func<FontiSettings, bool> isValid)
    {
        Key = key;
        Rule = rule;
        this.apply = apply;
        this.isValid = isValid;
    }

    public static IReadOnlyList<Setting> All { get; } =
    [
        new("agent-queue", "Choose here or tutti.",
            (s, text) => s with { AgentQueue = text }, s => s.AgentQueue is "here" or "tutti"),
        new("tutti-fallback", "Choose wait or here.",
            (s, text) => s with { TuttiFallback = text }, s => s.TuttiFallback is "wait" or "here"),
        new("tutti-address", "Enter an HTTPS address without a path or credentials.",
            (s, text) => s with { TuttiAddress = text.TrimEnd('/') },
            s => Uri.TryCreate(s.TuttiAddress, UriKind.Absolute, out var uri) && uri.Scheme == "https"
                && uri.UserInfo.Length == 0 && uri.GetLeftPart(UriPartial.Authority).Equals(s.TuttiAddress.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)),
        new("contact",
            "Enter an email address or a web address, like you@example.com or https://example.com.",
            (s, text) => s with { Contact = text },
            s => s.Contact is null || IsContact(s.Contact)),
        new("delay",
            "Enter at least 1 second.",
            (s, text) => Number(text) is { } seconds ? s with { DelaySeconds = seconds } : null,
            s => double.IsFinite(s.DelaySeconds) && s.DelaySeconds >= 1),
        new("max-requests-per-day",
            "Enter a whole number from 1 to 100,000.",
            (s, text) => WholeNumber(text) is { } requests ? s with { MaxRequestsPerDay = requests } : null,
            s => s.MaxRequestsPerDay is >= 1 and <= 100_000),
        new("model",
            "Enter the name of a model.",
            (s, text) => s with { Model = text },
            s => !string.IsNullOrWhiteSpace(s.Model)),
        new("max-tokens-per-day",
            "Enter a whole number of at least 1.",
            (s, text) => WholeNumber(text) is { } tokens ? s with { MaxTokensPerDay = tokens } : null,
            s => s.MaxTokensPerDay >= 1),
    ];

    public string Key { get; }

    /// <summary>What to tell the owner when a value does not meet the rule. It never repeats the value.</summary>
    public string Rule { get; }

    public static Setting? Find(string key) => All.FirstOrDefault(s => s.Key == key);

    public bool IsValid(FontiSettings settings) => isValid(settings);

    /// <summary>Returns the settings with this one changed, or refuses the text.</summary>
    public FontiSettings Apply(FontiSettings settings, string text) =>
        apply(settings, text.Trim()) is { } changed && isValid(changed) ? changed : throw new InvalidInputException(Rule);

    private static double? Number(string text) =>
        double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static int? WholeNumber(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

    /// <summary>The contact goes inside a comment in the User-Agent header, so it may not end the comment or the header.</summary>
    private static bool IsContact(string text)
    {
        if (text.Length is 0 or > 200 || text.Any(c => c is <= ' ' or > '~' or '(' or ')' or '\\'))
        {
            return false;
        }

        if (Uri.TryCreate(text, UriKind.Absolute, out var url) && url.Scheme is "http" or "https")
        {
            return url.Host.Length > 0 && url.UserInfo.Length == 0;
        }

        return MailAddress.TryCreate(text, out var mail) && mail.Address == text && mail.Host.Contains('.');
    }
}
