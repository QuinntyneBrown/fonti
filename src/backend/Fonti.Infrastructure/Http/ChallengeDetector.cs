using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;

namespace Fonti.Infrastructure.Http;

/// <summary>What a site asks for before it shows a page.</summary>
public enum Challenge
{
    None,
    SignIn,

    /// <summary>A payment, or proof of being human.</summary>
    Other,
}

/// <summary>
/// Recognises a sign-in page, a paywall or a bot check, so that the request ends there (L2-026).
/// A login box or a CAPTCHA on an ordinary page is not enough: many sites have one in a corner.
/// </summary>
public static partial class ChallengeDetector
{
    public const string Message = "The source asked for a sign-in or a bot check";

    private const int Inspected = 256 * 1024;

    public static bool IsSignIn(Uri url) => SignInPath().IsMatch(url.AbsolutePath);

    public static async Task<Challenge> DetectAsync(int status, HttpResponseHeaders headers, string? mediaType, Stream body, CancellationToken cancellationToken)
    {
        if (status is 402 or 407 || headers.Contains("cf-mitigated") || headers.Contains("x-amzn-waf-action"))
        {
            return Challenge.Other;
        }

        if (status == 401)
        {
            return Challenge.SignIn;
        }

        if (mediaType is not ("text/html" or "application/xhtml+xml"))
        {
            return Challenge.None;
        }

        var buffer = new byte[(int)Math.Min(Inspected, body.Length)];
        await body.ReadExactlyAsync(buffer, cancellationToken);
        body.Position = 0;
        var page = Encoding.UTF8.GetString(buffer);
        if (BotCheckPage().IsMatch(page) || (status >= 400 && BotCheckWidget().IsMatch(page)) || Paywall().IsMatch(page))
        {
            return Challenge.Other;
        }

        return SignInTitle().IsMatch(page) && PasswordBox().IsMatch(page) ? Challenge.SignIn : Challenge.None;
    }

    [GeneratedRegex(@"/(log-?in|sign-?in|log-?on|sso|oauth2?/authorize)(/|\.\w+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex SignInPath();

    [GeneratedRegex(@"<title>\s*(Just a moment\.\.\.|Attention Required! \| Cloudflare|Access to this page has been denied|Pardon Our Interruption|Are you a robot\?)|_Incapsula_Resource|captcha-delivery\.com|id=[""']px-captcha", RegexOptions.IgnoreCase)]
    private static partial Regex BotCheckPage();

    [GeneratedRegex(@"g-recaptcha|h-captcha|cf-turnstile|challenge-platform", RegexOptions.IgnoreCase)]
    private static partial Regex BotCheckWidget();

    [GeneratedRegex(@"<title>\s*(sign|log)[ -]?(in|on)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SignInTitle();

    [GeneratedRegex(@"<input\b[^>]*\btype\s*=\s*[""']?password", RegexOptions.IgnoreCase)]
    private static partial Regex PasswordBox();

    [GeneratedRegex(@"""isAccessibleForFree""\s*:\s*""?false", RegexOptions.IgnoreCase)]
    private static partial Regex Paywall();
}
