using System.IO;

namespace Werk.Primitives.IO;

/// <summary>
/// Wraps a <see cref="Stream"/> so disposing this wrapper leaves <paramref name="innerStream"/> open.
/// </summary>
/// <param name="innerStream">The stream to leave open on disposal.</param>
public sealed partial class NonClosingStream(Stream innerStream)
    : DelegatingStream(innerStream, leaveOpen: true);
