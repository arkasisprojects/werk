using System;
using System.Net.Http;
using System.Net.Mime;
using System.Threading;
using System.Threading.Tasks;
using Werk.Primitives.Errors;
using Werk.Primitives.Serialization.Json;

namespace Werk.Networking;

/// <summary>
/// Provides HTTP response validation helpers that extract structured error messages from JSON error payloads.
/// </summary>
public static partial class HttpResponseMessageExtensions
{
    extension(HttpResponseMessage @this)
    {
        /// <summary>
        /// Ensures the response indicates success; otherwise attempts to deserialize <typeparamref name="TError"/> from JSON content to throw an <see cref="HttpRequestException"/> with its message and status code, falling back to <see cref="HttpResponseMessage.EnsureSuccessStatusCode"/>.
        /// </summary>
        /// <typeparam name="TError">The error payload type implementing <see cref="IJsonDeserializable{TSelf}"/> and <see cref="IHttpErrorResponse"/>.</typeparam>
        /// <param name="cancellationToken">A token to cancel reading or deserializing the error body.</param>
        /// <returns>A task representing the asynchronous validation operation.</returns>
        /// <remarks>
        /// Non-critical deserialization failures (except cancellation) are ignored so the method falls back to <see cref="HttpResponseMessage.EnsureSuccessStatusCode"/>.
        /// When a non-whitespace error message is extracted, the response content is disposed before throwing.
        /// </remarks>
        /// <exception cref="HttpRequestException">The response status code does not indicate success.</exception>
        /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
        public async Task ValidateOrThrowAsync<TError>(
            CancellationToken cancellationToken = default
        )
            where TError : IJsonDeserializable<TError>, IHttpErrorResponse
        {
            if (@this.IsSuccessStatusCode)
            {
                return;
            }

            string? errorMessage = null;
            if (
                @this.Content.Headers.ContentLength is not 0
                && IsJsonMediaType(@this.Content.Headers.ContentType?.MediaType)
            )
            {
                try
                {
                    errorMessage = (
                        await @this.Content.ReadJsonAsync<TError>(cancellationToken)
                    ).Message;
                }
                catch (Exception ex) when (!ex.IsCritical && !ex.IsCancellation(cancellationToken))
                { }
            }

            if (!string.IsNullOrWhiteSpace(errorMessage))
            {
                @this.Content.Dispose();
                throw new HttpRequestException(
                    errorMessage,
                    inner: null,
                    statusCode: @this.StatusCode
                );
            }

            _ = @this.EnsureSuccessStatusCode();
        }
    }

    private static bool IsJsonMediaType(string? mediaType)
    {
        return mediaType is not null
            && (
                mediaType.Equals(
                    MediaTypeNames.Application.Json,
                    StringComparison.OrdinalIgnoreCase
                ) || mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase)
            );
    }
}
