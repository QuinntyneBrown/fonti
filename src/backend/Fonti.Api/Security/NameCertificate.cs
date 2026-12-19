using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Fonti.Api.Security;

/// <summary>
/// The certificate fonti serve shows for the name it answers to with HTTPS (L2-086). Fonti makes it
/// itself and signs it itself, for that one name; a browser accepts it once this computer is told to
/// trust it, which scripts/install.mjs does. It is no certificate authority: it can vouch for
/// nothing but the name.
/// </summary>
public static class NameCertificate
{
    /// <summary>Under the 825 days Apple allows a server's certificate.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(820);

    /// <summary>A certificate with less than this left is replaced when Fonti starts.</summary>
    public static readonly TimeSpan Margin = TimeSpan.FromDays(30);

    /// <summary>The certificate without its key, which the computer is told to trust.</summary>
    public static string PublicFile(string folder, string name) => Path.Combine(folder, $"{name.ToLowerInvariant()}.crt");

    private static string KeyFile(string folder, string name) => Path.Combine(folder, $"{name.ToLowerInvariant()}.pfx");

    /// <summary>The certificate kept in the folder for the name, or a new one if there is none that is good for a month more.</summary>
    public static X509Certificate2 Ensure(string folder, string name, DateTimeOffset now)
    {
        var kept = KeyFile(folder, name);
        var shown = PublicFile(folder, name);
        if (File.Exists(kept) && File.Exists(shown))
        {
            try
            {
                var found = X509CertificateLoader.LoadPkcs12FromFile(kept, null);
                if (found.HasPrivateKey && found.MatchesHostname(name) && found.NotBefore <= now.LocalDateTime && found.NotAfter >= (now + Margin).LocalDateTime
                    && File.ReadAllText(shown).Trim() == found.ExportCertificatePem().Trim())
                {
                    return found;
                }

                found.Dispose();
            }
            catch (CryptographicException)
            {
                // A file that is not a certificate is replaced.
            }
        }

        using var key = RSA.Create(2048);
        var request = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(certificateAuthority: false, hasPathLengthConstraint: false, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1", "Server Authentication")], critical: false));
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName(name);
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, critical: false));
        using var made = request.CreateSelfSigned(now.AddDays(-1), now + Lifetime);
        var exported = made.Export(X509ContentType.Pkcs12);

        CreateFolder(folder);
        Write(kept, file => File.WriteAllBytes(file, exported));
        Write(shown, file => File.WriteAllText(file, made.ExportCertificatePem() + Environment.NewLine));

        // From the file's bytes: on Windows a key that was only ever in memory cannot answer a browser.
        return X509CertificateLoader.LoadPkcs12(exported, null);
    }

    private static void CreateFolder(string folder)
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(folder);
        }
        else
        {
            Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>Writes the file where only the owner reads it, whole or not at all.</summary>
    private static void Write(string file, Action<string> write)
    {
        var next = file + ".new";
        write(next);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(next, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        File.Move(next, file, overwrite: true);
    }
}
