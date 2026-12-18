using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Fonti.Application.Runs;
using Fonti.Application.Secrets;
using Fonti.Domain.Events;
using Fonti.Infrastructure.DataFolders;

namespace Fonti.Infrastructure.Output;

/// <summary>
/// Writes each job's events to <c>output/&lt;topic&gt;/&lt;source-id&gt;/&lt;yyyyMMddTHHmmssZ&gt;.json</c> through a
/// temporary file in the same folder (L2-034). Paths are built only from slugs (L2-029), and secrets
/// are masked in what is written (L2-031).
/// </summary>
public sealed partial class EventFiles(DataFolder folder, SecretMasker masker, TimeProvider clock) : IEventFiles
{
    public const string TemporaryExtension = ".tmp";

    private static readonly TimeSpan Abandoned = TimeSpan.FromHours(1);

    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public IEventFile Create(string topic, string sourceId, DateTimeOffset at)
    {
        var output = Path.GetFullPath(folder.Output);
        var directory = Path.GetFullPath(Path.Combine(output, Slug(topic), Slug(sourceId)));
        if (!directory.StartsWith(output + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("The path would leave the output folder.", nameof(topic));
        }

        return new EventFile(directory, at.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture), masker);
    }

    public void Sweep()
    {
        if (!Directory.Exists(folder.Output))
        {
            return;
        }

        var before = clock.GetUtcNow().UtcDateTime - Abandoned;
        foreach (var file in Directory.EnumerateFiles(folder.Output, "*" + TemporaryExtension, SearchOption.AllDirectories))
        {
            try
            {
                if (File.GetLastWriteTimeUtc(file) < before)
                {
                    File.Delete(file);
                }
            }
            catch (IOException)
            {
                // A job that is still writing it keeps it open.
            }
        }
    }

    /// <summary>Only a slug is used in a path, so that no part of it can leave the output folder.</summary>
    private static string Slug(string value) =>
        SlugPattern().IsMatch(value) ? value : throw new ArgumentException($"{value} is not a slug, so it cannot name a folder.", nameof(value));

    [GeneratedRegex("^[a-z0-9][a-z0-9_-]{0,99}$")]
    private static partial Regex SlugPattern();

    private sealed class EventFile(string directory, string name, SecretMasker masker) : IEventFile
    {
        /// <summary>What is held before it is written. It does not grow with the source (L2-032).</summary>
        private const int Buffer = 64 * 1024;

        private readonly string temporary = Path.Combine(directory, $"{name}.json.{Guid.NewGuid():N}{TemporaryExtension}");
        private FileStream? stream;
        private Utf8JsonWriter? writer;
        private bool committed;

        public async Task WriteAsync(OggioEvent item, CancellationToken cancellationToken)
        {
            if (writer is null)
            {
                Directory.CreateDirectory(directory);
                stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, Buffer, useAsync: true);
                writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
                writer.WriteStartObject();
                writer.WriteStartArray("events");
            }

            writer.WriteRawValue(masker.Mask(JsonSerializer.Serialize(item, Format)));

            // Events leave for the file a buffer at a time: a write for each event is most of the time a large job takes.
            if (writer.BytesPending >= Buffer)
            {
                await writer.FlushAsync(cancellationToken);
            }
        }

        public async Task<string> CommitAsync(CancellationToken cancellationToken)
        {
            if (writer is null || stream is null)
            {
                throw new InvalidOperationException("No event was written.");
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
            await writer.FlushAsync(cancellationToken);
            stream.Flush(flushToDisk: true);
            await CloseAsync();
            var final = Path.Combine(directory, name + ".json");
            for (var copy = 2; File.Exists(final); copy++)
            {
                final = Path.Combine(directory, $"{name}-{copy}.json");
            }

            File.Move(temporary, final);
            committed = true;
            return final;
        }

        public async ValueTask DisposeAsync()
        {
            await CloseAsync();
            if (!committed && File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }

        private async Task CloseAsync()
        {
            if (writer is not null)
            {
                await writer.DisposeAsync();
                writer = null;
            }

            if (stream is not null)
            {
                await stream.DisposeAsync();
                stream = null;
            }
        }
    }
}
