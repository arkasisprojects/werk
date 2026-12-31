using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Werk.Primitives.IO;
using Werk.Primitives.Serialization.Json;

namespace Werk.Networking;

/// <summary>
/// Builds and sends an <see cref="HttpRequestMessage"/> with escaped path segments, query parameters, headers, options, and JSON or stream content.
/// </summary>
/// <remarks>
/// Instances are intended for single-request use, particularly when <see cref="WithStream"/> is called because it captures the caller's stream once and shares the parsed <see cref="MediaTypeHeaderValue"/>.
/// <see cref="WithHeader"/> targets request headers (<see cref="HttpRequestMessage.Headers"/>) rather than content headers.
/// Without <see cref="WithBaseUri"/>, requests use relative URIs against <see cref="HttpClient.BaseAddress"/>; calling <see cref="WithJson{T}"/> or <see cref="WithStream"/> replaces any previously configured body, while <see cref="WithQuery"/> and <see cref="WithHeader"/> append.
/// </remarks>
public sealed partial class HttpRequestBuilder
{
    private readonly HttpClient _client;
    private readonly HttpMethod _method;
    private readonly string _relativePath;

    private Uri? _baseUri;
    private List<string>? _queryPairs;
    private Func<HttpContent>? _contentFactory;
    private List<(string Name, string Value)>? _headers;
    private List<(string Key, object? Value)>? _options;

    internal HttpRequestBuilder(
        HttpClient client,
        HttpMethod method,
        ReadOnlySpan<string> pathSegments
    )
    {
        _client = client;
        _method = method;
        _relativePath = FormatPathSegments(pathSegments);
    }

    /// <summary>
    /// Overrides the request base URI so the request is sent as an absolute URI rather than relative to <see cref="HttpClient.BaseAddress"/>.
    /// </summary>
    /// <param name="baseUri">The absolute HTTP or HTTPS base URI without query or fragment components.</param>
    /// <returns>This builder instance for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="baseUri"/> is relative, uses a scheme other than HTTP/HTTPS, or contains a query or fragment.</exception>
    public HttpRequestBuilder WithBaseUri(Uri baseUri)
    {
        if (!baseUri.IsAbsoluteUri)
        {
            throw new ArgumentException("Base URI must be an absolute URI.", nameof(baseUri));
        }

        if (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException(
                "Base URI must use the HTTP or HTTPS scheme.",
                nameof(baseUri)
            );
        }

        string raw = baseUri.AbsoluteUri;
        if (raw.Contains('?') || raw.Contains('#'))
        {
            throw new ArgumentException(
                "Base URI cannot contain a query or fragment.",
                nameof(baseUri)
            );
        }

        _baseUri = baseUri;
        return this;
    }

    /// <summary>
    /// Appends a URI-escaped query parameter; silently skipped when <paramref name="value"/> is <see langword="null"/>, empty, or whitespace.
    /// </summary>
    /// <param name="key">The non-empty, non-whitespace query parameter name.</param>
    /// <param name="value">The query parameter value, or <see langword="null"/>/whitespace to omit the parameter.</param>
    /// <returns>This builder instance for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <see langword="null"/>, empty, or whitespace.</exception>
    public HttpRequestBuilder WithQuery(string key, string? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (string.IsNullOrWhiteSpace(value))
        {
            return this;
        }

        _queryPairs ??= [];
        _queryPairs.Add($"{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}");
        return this;
    }

    /// <summary>
    /// Sets the request body to a <see cref="Utf8JsonContent{T}"/> payload serialized on send.
    /// </summary>
    /// <typeparam name="T">The JSON-serializable payload type.</typeparam>
    /// <param name="value">The payload value to serialize.</param>
    /// <returns>This builder instance for fluent chaining.</returns>
    public HttpRequestBuilder WithJson<T>(T value)
        where T : IJsonSerializable
    {
        _contentFactory = () => new Utf8JsonContent<T>(value);
        return this;
    }

    /// <summary>
    /// Sets the request body to a <see cref="StreamContent"/> wrapping <paramref name="content"/> in a <see cref="NonClosingStream"/> so disposing the request leaves <paramref name="content"/> open.
    /// </summary>
    /// <param name="content">The readable content stream.</param>
    /// <param name="mediaType">The MIME media type parsed via <see cref="MediaTypeHeaderValue.Parse(string)"/>.</param>
    /// <returns>This builder instance for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="mediaType"/> is <see langword="null"/>, empty, or whitespace.</exception>
    /// <exception cref="FormatException"><paramref name="mediaType"/> is not a valid media type header value.</exception>
    public HttpRequestBuilder WithStream(Stream content, string mediaType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        MediaTypeHeaderValue contentType = MediaTypeHeaderValue.Parse(mediaType);
        _contentFactory = () =>
            new StreamContent(new NonClosingStream(content))
            {
                Headers = { ContentType = contentType },
            };
        return this;
    }

    /// <summary>
    /// Adds a request header; silently skipped when <paramref name="value"/> is <see langword="null"/>, empty, or whitespace.
    /// </summary>
    /// <param name="name">The non-empty, non-whitespace header name.</param>
    /// <param name="value">The header value, or <see langword="null"/>/whitespace to omit the header.</param>
    /// <returns>This builder instance for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is <see langword="null"/>, empty, or whitespace.</exception>
    public HttpRequestBuilder WithHeader(string name, string? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return this;
        }

        _headers ??= [];
        _headers.Add((name, value));
        return this;
    }

    /// <summary>
    /// Sets an entry in <see cref="HttpRequestMessage.Options"/>.
    /// </summary>
    /// <typeparam name="TValue">The option value type.</typeparam>
    /// <param name="key">The strongly typed request option key.</param>
    /// <param name="value">The option value to attach to the request.</param>
    /// <returns>This builder instance for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="key"/> has a <see langword="null"/>, empty, or whitespace key name.</exception>
    public HttpRequestBuilder WithOption<TValue>(HttpRequestOptionsKey<TValue> key, TValue value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Key, nameof(key));
        _options ??= [];
        _options.Add((key.Key, value));
        return this;
    }

    /// <summary>
    /// Constructs and sends the HTTP request using <see cref="HttpCompletionOption.ResponseContentRead"/>.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel sending the request.</param>
    /// <returns>A task producing the received <see cref="HttpResponseMessage"/>.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public Task<HttpResponseMessage> SendAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpCompletionOption.ResponseContentRead, cancellationToken);
    }

    /// <summary>
    /// Constructs and sends the HTTP request with the specified <paramref name="completionOption"/>.
    /// </summary>
    /// <param name="completionOption">Determines when the send operation completes relative to response buffering.</param>
    /// <param name="cancellationToken">A token to cancel sending the request.</param>
    /// <returns>A task producing the received <see cref="HttpResponseMessage"/>.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public async Task<HttpResponseMessage> SendAsync(
        HttpCompletionOption completionOption,
        CancellationToken cancellationToken = default
    )
    {
        using HttpRequestMessage request = new(_method, BuildRequestUri());

        if (_headers is not null)
        {
            foreach ((string name, string value) in _headers)
            {
                request.Headers.Add(name, value);
            }
        }

        if (_options is not null)
        {
            IDictionary<string, object?> options = request.Options;
            foreach ((string key, object? value) in _options)
            {
                options[key] = value;
            }
        }

        if (_contentFactory is not null)
        {
            request.Content = _contentFactory();
        }

        return await _client.SendAsync(request, completionOption, cancellationToken);
    }

    private Uri BuildRequestUri()
    {
        string path;
        UriKind kind;
        if (_baseUri is null)
        {
            path = _relativePath;
            kind = UriKind.Relative;
        }
        else
        {
            string baseRaw = _baseUri.AbsoluteUri;
            path =
                _relativePath.Length == 0 ? baseRaw
                : baseRaw.EndsWith('/') ? $"{baseRaw}{_relativePath}"
                : $"{baseRaw}/{_relativePath}";
            kind = UriKind.Absolute;
        }

        string rawUri = _queryPairs is { Count: > 0 }
            ? $"{path}?{string.Join('&', _queryPairs)}"
            : path;
        return new(rawUri, kind);
    }

    private static string FormatPathSegments(ReadOnlySpan<string> pathSegments)
    {
        if (pathSegments.IsEmpty)
        {
            return string.Empty;
        }

        string[] escaped = new string[pathSegments.Length];
        for (int i = 0; i < pathSegments.Length; i++)
        {
            string segment = pathSegments[i];
            if (string.IsNullOrWhiteSpace(segment) || segment is "." or "..")
            {
                throw new ArgumentException(
                    "URI path segment cannot be empty, whitespace, or a dot segment.",
                    nameof(pathSegments)
                );
            }

            escaped[i] = Uri.EscapeDataString(segment);
        }

        return string.Join('/', escaped);
    }
}
