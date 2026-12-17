using Fonti.Domain.Secrets;

namespace Fonti.Application.Secrets;

/// <summary>Reads a secret at the moment it is needed, and masks it from then on (L2-031).</summary>
public interface ISecretResolver
{
    /// <exception cref="FontiException">The secret is not set.</exception>
    string Resolve(SecretRef secret);
}
