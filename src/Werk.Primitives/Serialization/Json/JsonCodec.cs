using System;
using System.Buffers;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Werk.Primitives.Collections;

namespace Werk.Primitives.Serialization.Json;

/// <summary>
/// Provides reflection-free JSON serialization and deserialization entry points for <see cref="IJsonSerializable"/> and <see cref="IJsonDeserializable{TSelf}"/> types.
/// </summary>
public static partial class JsonCodec
{
    /// <summary>
    /// Parses a JSON string and deserializes the root element into <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target type implementing <see cref="IJsonDeserializable{TSelf}"/>.</typeparam>
    /// <param name="json">The JSON text to parse.</param>
    /// <param name="options">Optional JSON document parser options.</param>
    /// <returns>The deserialized <typeparamref name="T"/> instance.</returns>
    /// <exception cref="JsonException"><paramref name="json"/> is not valid JSON.</exception>
    public static T Deserialize<T>(string json, JsonDocumentOptions options = default)
        where T : IJsonDeserializable<T>
    {
        using JsonDocument document = JsonDocument.Parse(json, options);
        return T.FromJson(document.RootElement);
    }

    /// <summary>
    /// Parses a UTF-8 JSON buffer and deserializes the root element into <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target type implementing <see cref="IJsonDeserializable{TSelf}"/>.</typeparam>
    /// <param name="utf8Json">The UTF-8 encoded JSON bytes to parse.</param>
    /// <param name="options">Optional JSON document parser options.</param>
    /// <returns>The deserialized <typeparamref name="T"/> instance.</returns>
    /// <exception cref="JsonException"><paramref name="utf8Json"/> is not valid JSON.</exception>
    public static T Deserialize<T>(
        ReadOnlyMemory<byte> utf8Json,
        JsonDocumentOptions options = default
    )
        where T : IJsonDeserializable<T>
    {
        using JsonDocument document = JsonDocument.Parse(utf8Json, options);
        return T.FromJson(document.RootElement);
    }

    /// <summary>
    /// Asynchronously parses a UTF-8 JSON stream and deserializes the root element into <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target type implementing <see cref="IJsonDeserializable{TSelf}"/>.</typeparam>
    /// <param name="stream">The readable UTF-8 JSON input stream (left open after reading).</param>
    /// <param name="options">Optional JSON document parser options.</param>
    /// <param name="cancellationToken">A token to cancel reading or parsing.</param>
    /// <returns>A task producing the deserialized <typeparamref name="T"/> instance.</returns>
    /// <exception cref="JsonException">The stream content is not valid JSON.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public static async Task<T> DeserializeAsync<T>(
        Stream stream,
        JsonDocumentOptions options = default,
        CancellationToken cancellationToken = default
    )
        where T : IJsonDeserializable<T>
    {
        using JsonDocument document = await JsonDocument.ParseAsync(
            stream,
            options,
            cancellationToken
        );
        return T.FromJson(document.RootElement);
    }

    /// <summary>
    /// Serializes <paramref name="value"/> to a JSON string.
    /// </summary>
    /// <typeparam name="T">The source type implementing <see cref="IJsonSerializable"/>.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <param name="options">Optional JSON writer options.</param>
    /// <returns>The serialized JSON string.</returns>
    public static string Serialize<T>(T value, JsonWriterOptions options = default)
        where T : IJsonSerializable
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer, options))
        {
            value.ToJson(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>
    /// Serializes <paramref name="value"/> as UTF-8 JSON to <paramref name="stream"/> and flushes the output.
    /// </summary>
    /// <typeparam name="T">The source type implementing <see cref="IJsonSerializable"/>.</typeparam>
    /// <param name="stream">The writable output stream (left open).</param>
    /// <param name="value">The value to serialize.</param>
    /// <param name="options">Optional JSON writer options.</param>
    /// <remarks>
    /// Buffered bytes are discarded without writing to <paramref name="stream"/> if <see cref="IJsonSerializable.ToJson"/> throws.
    /// </remarks>
    public static void Serialize<T>(Stream stream, T value, JsonWriterOptions options = default)
        where T : IJsonSerializable
    {
        using Utf8JsonWriter writer = new(stream, options);
        try
        {
            value.ToJson(writer);
            writer.Flush();
        }
        finally
        {
            writer.Reset(Stream.Null);
        }
    }

    /// <summary>
    /// Serializes <paramref name="value"/> to a UTF-8 JSON <see cref="SafeArray{T}"/>.
    /// </summary>
    /// <typeparam name="T">The source type implementing <see cref="IJsonSerializable"/>.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <param name="options">Optional JSON writer options.</param>
    /// <returns>A <see cref="SafeArray{T}"/> containing the UTF-8 encoded JSON bytes.</returns>
    public static SafeArray<byte> SerializeToUtf8Bytes<T>(
        T value,
        JsonWriterOptions options = default
    )
        where T : IJsonSerializable
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer, options))
        {
            value.ToJson(writer);
        }

        return SafeArrayMarshal.AsSafeArray(buffer.WrittenSpan.ToArray());
    }

    /// <summary>
    /// Buffers <paramref name="value"/> as UTF-8 JSON in pooled memory and asynchronously flushes it to <paramref name="stream"/>.
    /// </summary>
    /// <typeparam name="T">The source type implementing <see cref="IJsonSerializable"/>.</typeparam>
    /// <param name="stream">The writable output stream (left open).</param>
    /// <param name="value">The value to serialize.</param>
    /// <param name="options">Optional JSON writer options.</param>
    /// <param name="cancellationToken">A token to cancel writing to <paramref name="stream"/>.</param>
    /// <returns>A task representing the asynchronous serialization operation.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    /// <remarks>
    /// Uses the internal pooled buffer of <see cref="Utf8JsonWriter"/> to avoid unpooled heap allocations.
    /// Buffered bytes are discarded without writing to <paramref name="stream"/> if serialization throws or <paramref name="cancellationToken"/> is canceled.
    /// </remarks>
    public static async Task SerializeAsync<T>(
        Stream stream,
        T value,
        JsonWriterOptions options = default,
        CancellationToken cancellationToken = default
    )
        where T : IJsonSerializable
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using Utf8JsonWriter writer = new(stream, options);
        try
        {
            value.ToJson(writer);
            await writer.FlushAsync(cancellationToken);
        }
        finally
        {
            writer.Reset(Stream.Null);
        }
    }
}
