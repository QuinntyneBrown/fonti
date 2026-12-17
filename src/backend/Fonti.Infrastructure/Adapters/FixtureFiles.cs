using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Fonti.Application.Adapters;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Files;

namespace Fonti.Infrastructure.Adapters;

/// <summary>
/// Keeps a source's fixture in adapters/&lt;source-id&gt;/fixture.json, which the owner can read
/// and edit, and the one before it in fixture.previous.json (L2-014).
/// </summary>
public sealed class FixtureFiles(DataFolder folder) : IFixtureStore
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<Fixture?> LoadAsync(string sourceId, CancellationToken cancellationToken)
    {
        var path = PathOf(sourceId);
        if (!File.Exists(path))
        {
            return null;
        }

        await using var file = File.OpenRead(path);
        var saved = await JsonSerializer.DeserializeAsync<SavedFixture>(file, Format, cancellationToken)
            ?? throw new Application.FontiException($"The fixture {path} is empty.");
        var body = saved.BodyBase64 is { } base64 ? Convert.FromBase64String(base64) : Encoding.UTF8.GetBytes(saved.Body ?? string.Empty);
        return new Fixture(saved.Url, saved.RecordedAt, saved.Status, saved.Headers, body, saved.Expected);
    }

    public async Task<string> SaveAsync(string sourceId, Fixture fixture, CancellationToken cancellationToken)
    {
        var path = PathOf(sourceId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path))
        {
            File.Copy(path, Path.Combine(Path.GetDirectoryName(path)!, "fixture.previous.json"), overwrite: true);
        }

        var text = TryUtf8(fixture.Body);
        var saved = new SavedFixture(
            fixture.Url, fixture.RecordedAt, fixture.Status, fixture.Headers, fixture.Expected, text, text is null ? Convert.ToBase64String(fixture.Body) : null);
        await AtomicFile.WriteAsync(path, file => JsonSerializer.SerializeAsync(file, saved, Format, cancellationToken));
        return path;
    }

    public async Task<string?> LoadCodeAsync(string sourceId, CancellationToken cancellationToken)
    {
        var path = CodeOf(sourceId);
        return File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken) : null;
    }

    public async Task<string> SaveCodeAsync(string sourceId, string code, CancellationToken cancellationToken)
    {
        var path = CodeOf(sourceId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await AtomicFile.WriteAsync(path, file => file.WriteAsync(new UTF8Encoding(false).GetBytes(code), cancellationToken).AsTask());
        return path;
    }

    private string CodeOf(string sourceId) => Path.Combine(Path.GetDirectoryName(PathOf(sourceId))!, "Adapter.cs");

    private static string? TryUtf8(byte[] body)
    {
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(body);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    // A source ID is checked before it gets here, so it is always src_ and digits.
    private string PathOf(string sourceId) =>
        Source.NumberIn(sourceId) is not null ? Path.Combine(folder.Adapters, sourceId, "fixture.json") : throw new ArgumentException("Not a source ID.", nameof(sourceId));

    /// <summary>The file: the expected items come first, because they are what an owner reads and edits.</summary>
    private sealed record SavedFixture(
        Uri Url, DateTimeOffset RecordedAt, int Status, IReadOnlyDictionary<string, string> Headers, IReadOnlyList<SourceItem> Expected,
        string? Body, string? BodyBase64);
}
