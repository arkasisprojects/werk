using System;

namespace Werk.Primitives.Errors;

/// <summary>
/// Provides a base class for expected domain or operational failures classified at <see cref="Microsoft.Extensions.Logging.LogLevel.Debug"/> by <see cref="ExceptionExtensions.GetLogLevel"/>.
/// </summary>
/// <param name="message">A message describing the expected failure.</param>
/// <param name="innerException">The underlying exception, if any.</param>
public abstract partial class ExpectedException(
    string? message = null,
    Exception? innerException = null
) : Exception(message, innerException);
