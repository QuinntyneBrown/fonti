using Microsoft.Data.Sqlite;

namespace Fonti.Cli.Tests.Acceptance;

/// <summary>
/// A data folder for one test, named by FONTI_HOME, so that no test reaches the real ~/.fonti.
/// The folder does not exist until a command creates it.
/// </summary>
internal sealed class TemporaryHome : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"fonti-test-{Guid.NewGuid():N}");

    public string Catalog => System.IO.Path.Combine(Path, "fonti.db");

    public string Config => System.IO.Path.Combine(Path, "config.json");

    public string? Variable(string name) => name == "FONTI_HOME" ? Path : null;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
