using System.Text.RegularExpressions;

namespace Fonti.Domain.Secrets;

/// <summary>
/// The name of the environment variable that holds a secret: the only form in which Fonti stores
/// one (L2-031). Names are capitals, digits and underscores, so a pasted key is refused.
/// </summary>
public sealed partial record SecretRef
{
    public const string Rule =
        "Enter the name of an environment variable, in capitals, digits and underscores, like ANTHROPIC_API_KEY. Never enter the key itself.";

    public SecretRef(string name)
    {
        // The value may be the secret, so the message never repeats it.
        if (!IsName(name))
        {
            throw new ArgumentException(Rule);
        }

        Name = name;
    }

    public string Name { get; }

    public static bool IsName(string? name) => name is not null && NamePattern().IsMatch(name);

    public override string ToString() => Name;

    [GeneratedRegex(@"\A[A-Z_][A-Z0-9_]*\z")]
    private static partial Regex NamePattern();
}
