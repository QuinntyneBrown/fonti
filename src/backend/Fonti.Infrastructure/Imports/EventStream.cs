using System.Text.Json;
using System.Text.Json.Nodes;

namespace Fonti.Infrastructure.Imports;

/// <summary>
/// Splits a file of the form <c>{"events": [...]}</c> into its events as it reads, keeping a buffer as large as
/// one event. What surrounds the events is kept as a shell, with the events left out, for the schema to check.
/// </summary>
internal sealed class EventStream(Stream stream)
{
    private static readonly JsonDocumentOptions NoDuplicates = new() { AllowDuplicateProperties = false };

    private byte[] buffer = new byte[64 * 1024];
    private int start;
    private int end;
    private bool final;
    private JsonReaderState state;
    private Place place = Place.Start;
    private string? property;
    private JsonNode? root;

    public enum Step
    {
        /// <summary>Call <see cref="ReadMoreAsync"/>, then Next again.</summary>
        NeedMore,

        /// <summary><see cref="Found"/> holds the next event.</summary>
        Event,

        /// <summary>The file has ended; <see cref="Root"/> holds its shell.</summary>
        Done,
    }

    private enum Place
    {
        Start,
        Property,
        Value,
        Events,
        End,
    }

    /// <summary>How many events have been taken.</summary>
    public int Events { get; set; }

    /// <summary>The event the last step found; null when the file has a null where an event should be.</summary>
    public JsonNode? Found { get; private set; }

    /// <summary>The file without its events: an object whose events is an empty array, or whatever else the file holds.</summary>
    public JsonNode? Root => root;

    public async Task ReadMoreAsync(CancellationToken cancellationToken)
    {
        if (start > 0)
        {
            Buffer.BlockCopy(buffer, start, buffer, 0, end - start);
            end -= start;
            start = 0;
        }

        if (end == buffer.Length)
        {
            Array.Resize(ref buffer, buffer.Length * 2);
        }

        var read = await stream.ReadAsync(buffer.AsMemory(end), cancellationToken);
        end += read;
        final = read == 0;
    }

    /// <exception cref="JsonException">The file is not valid JSON.</exception>
    public Step Next()
    {
        var reader = new Utf8JsonReader(buffer.AsSpan(start, end - start), final, state);
        while (true)
        {
            var before = reader.CurrentState;
            var consumed = reader.BytesConsumed;
            if (!reader.Read())
            {
                if (!final)
                {
                    return Wait(before, consumed);
                }

                return place == Place.End ? Step.Done : throw new JsonException("The file ends before its JSON does.");
            }

            switch (place)
            {
                case Place.Start when reader.TokenType == JsonTokenType.StartObject:
                    root = new JsonObject();
                    place = Place.Property;
                    break;
                case Place.Start:
                    if (!TryValue(ref reader, out var value))
                    {
                        return Wait(before, consumed);
                    }

                    root = value;
                    place = Place.End;
                    return Step.Done;
                case Place.Property when reader.TokenType == JsonTokenType.EndObject:
                    place = Place.End;
                    break;
                case Place.Property:
                    property = reader.GetString()!;
                    if (root!.AsObject().ContainsKey(property))
                    {
                        throw new JsonException($"The file has {property} twice.");
                    }

                    place = Place.Value;
                    break;
                case Place.Value when property == "events" && reader.TokenType == JsonTokenType.StartArray:
                    root!["events"] = new JsonArray();
                    place = Place.Events;
                    break;
                case Place.Value:
                    if (!TryValue(ref reader, out var other))
                    {
                        return Wait(before, consumed);
                    }

                    root![property!] = other;
                    place = Place.Property;
                    break;
                case Place.Events when reader.TokenType == JsonTokenType.EndArray:
                    place = Place.Property;
                    break;
                case Place.Events:
                    var from = (int)reader.TokenStartIndex;
                    if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray && !reader.TrySkip())
                    {
                        return Wait(before, consumed);
                    }

                    Found = Parse(buffer.AsSpan(start + from, (int)reader.BytesConsumed - from));
                    Take(reader.CurrentState, reader.BytesConsumed);
                    return Step.Event;
            }
        }
    }

    /// <summary>A value other than the events: an object or array is kept empty, since the schema refuses it whatever it holds.</summary>
    private bool TryValue(ref Utf8JsonReader reader, out JsonNode? value)
    {
        var from = (int)reader.TokenStartIndex;
        value = reader.TokenType switch
        {
            JsonTokenType.StartObject => new JsonObject(),
            JsonTokenType.StartArray => new JsonArray(),
            _ => null,
        };
        if (value is not null)
        {
            return reader.TrySkip();
        }

        value = Parse(buffer.AsSpan(start + from, (int)reader.BytesConsumed - from));
        return true;
    }

    private static JsonNode? Parse(ReadOnlySpan<byte> json)
    {
        try
        {
            return JsonNode.Parse(json, documentOptions: NoDuplicates);
        }
        catch (JsonException failure)
        {
            // Its line would count from the start of the event, not the file.
            throw new JsonException(failure.Message);
        }
    }

    private Step Wait(JsonReaderState before, long consumed)
    {
        Take(before, consumed);
        return Step.NeedMore;
    }

    private void Take(JsonReaderState after, long consumed)
    {
        state = after;
        start += (int)consumed;
    }
}
