using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Werk.Networking;

/// <summary>
/// Enforces HTTPS by rejecting any outgoing HTTP request whose URI scheme is not HTTPS.
/// </summary>
public sealed partial class HttpsEnforcementHandler : DelegatingHandler
{
    /// <summary>
    /// Validates that <paramref name="request"/> uses the HTTPS scheme before forwarding it synchronously to the inner handler.
    /// </summary>
    /// <param name="request">The outgoing HTTP request message.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The HTTP response message returned by the inner handler.</returns>
    /// <exception cref="InvalidOperationException"><see cref="HttpRequestMessage.RequestUri"/> is <see langword="null"/> or uses a scheme other than <c>https</c>.</exception>
    protected override HttpResponseMessage Send(
        HttpRequestMessage request,
        CancellationToken cancellationToken = default
    )
    {
        ValidateHttpsRequest(request);
        return base.Send(request, cancellationToken);
    }

    /// <summary>
    /// Validates that <paramref name="request"/> uses the HTTPS scheme before forwarding it asynchronously to the inner handler.
    /// </summary>
    /// <param name="request">The outgoing HTTP request message.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task producing the HTTP response message returned by the inner handler.</returns>
    /// <exception cref="InvalidOperationException"><see cref="HttpRequestMessage.RequestUri"/> is <see langword="null"/> or uses a scheme other than <c>https</c>.</exception>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken = default
    )
    {
        ValidateHttpsRequest(request);
        return base.SendAsync(request, cancellationToken);
    }

    private static void ValidateHttpsRequest(HttpRequestMessage request)
    {
        string? scheme = request.RequestUri?.Scheme;
        if (!string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Only HTTPS requests are permitted (rejected scheme: '{scheme}')."
            );
        }
    }
}
