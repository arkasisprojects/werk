using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Werk.Primitives.Serialization.Json;

namespace Werk.Networking;

/// <summary>
/// Serializes an <see cref="IJsonSerializable"/> value as UTF-8 <c>application/json</c> HTTP content via <see cref="JsonCodec"/>, avoiding reflection and intermediate UTF-16 string allocation.
/// </summary>
/// <typeparam name="T">The JSON-serializable payload type.</typeparam>
/// <remarks>
/// <see cref="SerializeToStreamAsync(Stream, TransportContext?, CancellationToken)"/> delegates to <see cref="JsonCodec.SerializeAsync{T}"/>, which buffers the serialized UTF-8 bytes in pooled memory before flushing asynchronously to avoid synchronous writes on async-only transport streams.
/// <see cref="TryComputeLength"/> always returns <see langword="false"/> because serialization is deferred until the content is sent.
/// </remarks>
public sealed partial class Utf8JsonContent<T> : HttpContent
    where T : IJsonSerializable
{
    private readonly T _value;

    /// <summary>
    /// Initializes a new <see cref="Utf8JsonContent{T}"/> wrapping <paramref name="value"/> with UTF-8 <c>application/json</c> content type.
    /// </summary>
    /// <param name="value">The JSON-serializable payload value.</param>
    public Utf8JsonContent(T value)
    {
        _value = value;
        Headers.ContentType = new(MediaTypeNames.Application.Json, Encoding.UTF8.WebName);
    }

    /// <summary>
    /// Synchronously serializes the wrapped value directly to <paramref name="stream"/> as UTF-8 JSON.
    /// </summary>
    /// <param name="stream">The target output stream.</param>
    /// <param name="context">Optional transport context (unused).</param>
    /// <param name="cancellationToken">A token checked before serialization begins.</param>
    /// <exception cref="System.OperationCanceledException"><paramref name="cancellationToken"/> is already canceled.</exception>
    protected override void SerializeToStream(
        Stream stream,
        TransportContext? context,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        JsonCodec.Serialize(stream, _value);
    }

    /// <summary>
    /// Asynchronously serializes the wrapped value as UTF-8 JSON via <see cref="JsonCodec.SerializeAsync{T}"/> and writes it to <paramref name="stream"/>.
    /// </summary>
    /// <param name="stream">The target output stream.</param>
    /// <param name="context">Optional transport context (unused).</param>
    /// <returns>A task representing the asynchronous serialization operation.</returns>
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        return SerializeToStreamAsync(stream, context, CancellationToken.None);
    }

    /// <summary>
    /// Asynchronously serializes the wrapped value as UTF-8 JSON via <see cref="JsonCodec.SerializeAsync{T}"/> and writes it to <paramref name="stream"/>.
    /// </summary>
    /// <param name="stream">The target output stream.</param>
    /// <param name="context">Optional transport context (unused).</param>
    /// <param name="cancellationToken">A token to cancel serialization or stream writes.</param>
    /// <returns>A task representing the asynchronous serialization operation.</returns>
    /// <exception cref="System.OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    protected override Task SerializeToStreamAsync(
        Stream stream,
        TransportContext? context,
        CancellationToken cancellationToken = default
    )
    {
        return JsonCodec.SerializeAsync(stream, _value, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reports that content length cannot be computed ahead of serialization by setting <paramref name="length"/> to <c>0</c> and returning <see langword="false"/>.
    /// </summary>
    /// <param name="length">Always set to <c>0</c>.</param>
    /// <returns>Always <see langword="false"/>.</returns>
    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }
}
