using Fonti.Domain.Sources;

namespace Fonti.Application.Adapters;

/// <summary>One response recorded from a source, with no credentials, and the items its adapter read from it (L2-014).</summary>
/// <param name="Url">The address that was requested, without keys.</param>
public sealed record Fixture(
    Uri Url, DateTimeOffset RecordedAt, int Status, IReadOnlyDictionary<string, string> Headers, byte[] Body, IReadOnlyList<SourceItem> Expected);

/// <summary>Keeps each source's fixture, the one before it, and the code of its generated adapter.</summary>
public interface IFixtureStore
{
    Task<Fixture?> LoadAsync(string sourceId, CancellationToken cancellationToken);

    /// <summary>Saves the fixture and keeps the one it replaces as a backup.</summary>
    /// <returns>Where it was saved.</returns>
    Task<string> SaveAsync(string sourceId, Fixture fixture, CancellationToken cancellationToken);

    /// <summary>The code of the source's generated adapter, or null if it has none.</summary>
    Task<string?> LoadCodeAsync(string sourceId, CancellationToken cancellationToken);

    /// <summary>Saves the code of the source's generated adapter, where the owner can read it.</summary>
    /// <returns>Where it was saved.</returns>
    Task<string> SaveCodeAsync(string sourceId, string code, CancellationToken cancellationToken);
}
