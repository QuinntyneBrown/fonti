namespace Fonti.Infrastructure.DataFolders;

/// <summary>Where Fonti keeps everything it writes: the folder FONTI_HOME names, or ~/.fonti (L2-005).</summary>
public sealed class DataFolder(string root)
{
    public const string Variable = "FONTI_HOME";

    public string Root { get; } = Path.GetFullPath(root);

    public string Catalog => Path.Combine(Root, "fonti.db");

    public string Config => Path.Combine(Root, "config.json");

    public string Profiles => Path.Combine(Root, "profiles");

    public string Adapters => Path.Combine(Root, "adapters");

    public string Output => Path.Combine(Root, "output");

    public string Logs => Path.Combine(Root, "logs");

    /// <summary>The certificates fonti serve makes for a name it answers to with HTTPS (L2-086).</summary>
    public string Certificates => Path.Combine(Root, "certificates");

    public static DataFolder Resolve(Func<string, string?> environment)
    {
        var home = environment(Variable);
        return new DataFolder(string.IsNullOrWhiteSpace(home)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".fonti")
            : home);
    }

    public void Create()
    {
        foreach (var folder in new[] { Root, Profiles, Adapters, Output, Logs })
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
    }
}
