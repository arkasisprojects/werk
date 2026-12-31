using System;

namespace Werk.Primitives.Errors;

/// <summary>
/// Represents an exception thrown when an unreachable or invariant-violating state is reached, classified as critical by <see cref="ExceptionExtensions"/> (<c>IsCritical</c>).
/// </summary>
/// <param name="message">A message describing the violated invariant.</param>
/// <param name="innerException">The underlying exception, if any.</param>
public sealed partial class ImpossibleStateException(
    string? message = "An impossible state was reached.",
    Exception? innerException = null
) : Exception(message, innerException);
