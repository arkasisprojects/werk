using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Werk.Primitives.Serialization.Json;

namespace Werk.Networking;

/// <summary>
/// Provides streaming JSON deserialization helpers for <see cref="HttpContent"/>.
/// </summary>
public static partial class HttpContentExtensions
{
    extension(HttpContent @this)
    {
        /// <summary>
        /// Reads the content stream and deserializes it as <typeparamref name="T"/> via <see cref="JsonCodec"/>.
        /// </summary>
        /// <typeparam name="T">The target type implementing <see cref="IJsonDeserializable{TSelf}"/>.</typeparam>
        /// <param name="cancellationToken">A token to cancel reading or JSON parsing.</param>
        /// <returns>A task producing the deserialized <typeparamref name="T"/> instance.</returns>
        /// <exception cref="System.Text.Json.JsonException">The content is not valid JSON.</exception>
        /// <exception cref="System.FormatException">The JSON payload does not conform to <typeparamref name="T"/>'s contract.</exception>
        /// <exception cref="System.OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
        public async Task<T> ReadJsonAsync<T>(CancellationToken cancellationToken = default)
            where T : IJsonDeserializable<T>
        {
            await using Stream stream = await @this.ReadAsStreamAsync(cancellationToken);
            return await JsonCodec.DeserializeAsync<T>(
                stream,
                cancellationToken: cancellationToken
            );
        }
    }
}
