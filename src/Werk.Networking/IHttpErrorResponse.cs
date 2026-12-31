namespace Werk.Networking;

/// <summary>
/// Represents an HTTP error payload exposing a human-readable message for exception reporting.
/// </summary>
public partial interface IHttpErrorResponse
{
    /// <summary>
    /// Gets the error message returned by the server.
    /// </summary>
    string Message { get; }
}
