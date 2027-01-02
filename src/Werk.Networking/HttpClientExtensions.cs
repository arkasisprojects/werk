using System;
using System.Net.Http;

namespace Werk.Networking;

/// <summary>
/// Provides fluent HTTP request builder entry points on <see cref="HttpClient"/>.
/// </summary>
public static partial class HttpClientExtensions
{
    extension(HttpClient @this)
    {
        /// <summary>
        /// Starts building an HTTP request with the specified method and unescaped path segments.
        /// </summary>
        /// <param name="method">The HTTP method to send.</param>
        /// <param name="pathSegments">Raw path segments to URI-escape and join with <c>'/'</c>.</param>
        /// <returns>A new <see cref="HttpRequestBuilder"/> targeting this client.</returns>
        /// <exception cref="ArgumentException">Any segment is empty, whitespace, <c>"."</c>, or <c>".."</c>.</exception>
        public HttpRequestBuilder Request(
            HttpMethod method,
            params ReadOnlySpan<string> pathSegments
        )
        {
            return new(@this, method, pathSegments);
        }

        /// <summary>
        /// Starts building an HTTP <c>GET</c> request with the specified unescaped path segments.
        /// </summary>
        /// <param name="pathSegments">Raw path segments to URI-escape and join with <c>'/'</c>.</param>
        /// <returns>A new <see cref="HttpRequestBuilder"/> configured for <see cref="HttpMethod.Get"/>.</returns>
        /// <exception cref="ArgumentException">Any segment is empty, whitespace, <c>"."</c>, or <c>".."</c>.</exception>
        public HttpRequestBuilder Get(params ReadOnlySpan<string> pathSegments)
        {
            return @this.Request(HttpMethod.Get, pathSegments);
        }

        /// <summary>
        /// Starts building an HTTP <c>HEAD</c> request with the specified unescaped path segments.
        /// </summary>
        /// <param name="pathSegments">Raw path segments to URI-escape and join with <c>'/'</c>.</param>
        /// <returns>A new <see cref="HttpRequestBuilder"/> configured for <see cref="HttpMethod.Head"/>.</returns>
        /// <exception cref="ArgumentException">Any segment is empty, whitespace, <c>"."</c>, or <c>".."</c>.</exception>
        public HttpRequestBuilder Head(params ReadOnlySpan<string> pathSegments)
        {
            return @this.Request(HttpMethod.Head, pathSegments);
        }

        /// <summary>
        /// Starts building an HTTP <c>QUERY</c> request with the specified unescaped path segments.
        /// </summary>
        /// <param name="pathSegments">Raw path segments to URI-escape and join with <c>'/'</c>.</param>
        /// <returns>A new <see cref="HttpRequestBuilder"/> configured for <see cref="HttpMethod.Query"/>.</returns>
        /// <exception cref="ArgumentException">Any segment is empty, whitespace, <c>"."</c>, or <c>".."</c>.</exception>
        public HttpRequestBuilder Query(params ReadOnlySpan<string> pathSegments)
        {
            return @this.Request(HttpMethod.Query, pathSegments);
        }

        /// <summary>
        /// Starts building an HTTP <c>POST</c> request with the specified unescaped path segments.
        /// </summary>
        /// <param name="pathSegments">Raw path segments to URI-escape and join with <c>'/'</c>.</param>
        /// <returns>A new <see cref="HttpRequestBuilder"/> configured for <see cref="HttpMethod.Post"/>.</returns>
        /// <exception cref="ArgumentException">Any segment is empty, whitespace, <c>"."</c>, or <c>".."</c>.</exception>
        public HttpRequestBuilder Post(params ReadOnlySpan<string> pathSegments)
        {
            return @this.Request(HttpMethod.Post, pathSegments);
        }

        /// <summary>
        /// Starts building an HTTP <c>PUT</c> request with the specified unescaped path segments.
        /// </summary>
        /// <param name="pathSegments">Raw path segments to URI-escape and join with <c>'/'</c>.</param>
        /// <returns>A new <see cref="HttpRequestBuilder"/> configured for <see cref="HttpMethod.Put"/>.</returns>
        /// <exception cref="ArgumentException">Any segment is empty, whitespace, <c>"."</c>, or <c>".."</c>.</exception>
        public HttpRequestBuilder Put(params ReadOnlySpan<string> pathSegments)
        {
            return @this.Request(HttpMethod.Put, pathSegments);
        }

        /// <summary>
        /// Starts building an HTTP <c>PATCH</c> request with the specified unescaped path segments.
        /// </summary>
        /// <param name="pathSegments">Raw path segments to URI-escape and join with <c>'/'</c>.</param>
        /// <returns>A new <see cref="HttpRequestBuilder"/> configured for <see cref="HttpMethod.Patch"/>.</returns>
        /// <exception cref="ArgumentException">Any segment is empty, whitespace, <c>"."</c>, or <c>".."</c>.</exception>
        public HttpRequestBuilder Patch(params ReadOnlySpan<string> pathSegments)
        {
            return @this.Request(HttpMethod.Patch, pathSegments);
        }

        /// <summary>
        /// Starts building an HTTP <c>DELETE</c> request with the specified unescaped path segments.
        /// </summary>
        /// <param name="pathSegments">Raw path segments to URI-escape and join with <c>'/'</c>.</param>
        /// <returns>A new <see cref="HttpRequestBuilder"/> configured for <see cref="HttpMethod.Delete"/>.</returns>
        /// <exception cref="ArgumentException">Any segment is empty, whitespace, <c>"."</c>, or <c>".."</c>.</exception>
        public HttpRequestBuilder Delete(params ReadOnlySpan<string> pathSegments)
        {
            return @this.Request(HttpMethod.Delete, pathSegments);
        }
    }
}
