using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Fonti.Api.Security;

/// <summary>
/// The one-time sign-in link and the browser sessions it starts (L2-052). Both last only as long as
/// fonti serve runs, so a restart asks for the new link it prints. When fonti serve keeps the link
/// in a file, each link that is used is followed by a new one (L2-085).
/// </summary>
public sealed class WebSession
{
    public const string Cookie = "fonti-session";
    public const string XsrfCookie = "fonti-xsrf";
    public const string XsrfHeader = "X-Fonti-Xsrf";

    private readonly ConcurrentDictionary<string, string> sessions = new();
    private readonly Lock gate = new();
    private string? signInToken = NewSecret();
    private Action<string>? renewed;

    /// <summary>The token in the link fonti serve prints. Null once it has been used.</summary>
    public string SignInToken => signInToken ?? throw new InvalidOperationException("The sign-in link has been used.");

    /// <summary>
    /// Makes each used token be followed by a new one, and tells <paramref name="keep"/> the token
    /// now, and each new one before the sign-in that used the last is answered.
    /// </summary>
    public void Renew(Action<string> keep)
    {
        lock (gate)
        {
            renewed = keep;
            keep(SignInToken);
        }
    }

    /// <summary>Exchanges the one-time token for a session and its CSRF token, or null if it is wrong or used.</summary>
    public (string Session, string Xsrf)? SignIn(string? token)
    {
        lock (gate)
        {
            if (signInToken is null || token is null || !Same(token, signInToken))
            {
                return null;
            }

            signInToken = renewed is null ? null : NewSecret();
            renewed?.Invoke(signInToken!);
        }

        var session = NewSecret();
        var xsrf = NewSecret();
        sessions[session] = xsrf;
        return (session, xsrf);
    }

    public bool IsSignedIn(string? session) => session is not null && sessions.ContainsKey(session);

    /// <summary>Whether the CSRF token is the one this session was given (L2-052).</summary>
    public bool Accepts(string? session, string? xsrf) =>
        session is not null && xsrf is not null && sessions.TryGetValue(session, out var expected) && Same(xsrf, expected);

    public void SignOut(string? session)
    {
        if (session is not null)
        {
            sessions.TryRemove(session, out _);
        }
    }

    private static string NewSecret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool Same(string a, string b) => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
