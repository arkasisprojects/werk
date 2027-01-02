using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Extensions.Logging;

namespace Werk.Primitives.Errors;

/// <summary>
/// Provides exception inspection, cancellation detection, and log-severity classification helpers.
/// </summary>
public static partial class ExceptionExtensions
{
    private const int MaxRecursionDepth = 64;

    extension(Exception @this)
    {
        /// <summary>
        /// Gets a value indicating whether this exception or any nested exception (up to depth 64) represents a fatal or programming-invariant failure that should not be swallowed.
        /// </summary>
        public bool IsCritical
        {
            get
            {
                return CheckCritical(@this, depth: 0);

                static bool CheckCritical(Exception? ex, int depth)
                {
                    while (ex is not null && depth < MaxRecursionDepth)
                    {
                        if (
                            ex
                            is OutOfMemoryException
                                or AccessViolationException
                                or StackOverflowException
                                or InsufficientExecutionStackException
                                or SEHException
                                or InvalidProgramException
                                or BadImageFormatException
                                or FileLoadException
                                or TypeInitializationException
                                or TypeLoadException
                                or MemberAccessException
                                or ThreadAbortException
                                or ImpossibleStateException
                                or UnreachableException
                        )
                        {
                            return true;
                        }

                        if (ex is AggregateException aggregate)
                        {
                            ReadOnlyCollection<Exception> innerExceptions =
                                aggregate.InnerExceptions;

                            for (int i = 0; i < innerExceptions.Count; i++)
                            {
                                if (CheckCritical(innerExceptions[i], depth + 1))
                                {
                                    return true;
                                }
                            }

                            return false;
                        }

                        ex = ex.InnerException;
                        depth++;
                    }

                    return false;
                }
            }
        }

        /// <summary>
        /// Determines whether this exception or any nested inner or aggregate exception (up to depth 64) is assignable to <typeparamref name="TException"/>.
        /// </summary>
        /// <typeparam name="TException">The exception type to search for.</typeparam>
        /// <returns><see langword="true"/> if a matching exception is found within the recursion limit; otherwise, <see langword="false"/>.</returns>
        public bool IsOrContains<TException>()
            where TException : Exception
        {
            return SearchRecursive(@this, depth: 0);

            static bool SearchRecursive(Exception? current, int depth)
            {
                while (current is not null && depth < MaxRecursionDepth)
                {
                    if (current is TException)
                    {
                        return true;
                    }

                    if (current is AggregateException aggregate)
                    {
                        ReadOnlyCollection<Exception> innerExceptions = aggregate.InnerExceptions;

                        for (int i = 0; i < innerExceptions.Count; i++)
                        {
                            if (SearchRecursive(innerExceptions[i], depth + 1))
                            {
                                return true;
                            }
                        }

                        return false;
                    }

                    current = current.InnerException;
                    depth++;
                }

                return false;
            }
        }

        /// <summary>
        /// Returns <see langword="true"/> when <paramref name="cancellationToken"/> is canceled, this exception is not critical, and all nested leaf exceptions are <see cref="OperationCanceledException"/>.
        /// </summary>
        /// <param name="cancellationToken">The caller cancellation token to check.</param>
        /// <returns><see langword="true"/> if the failure represents a cooperative cancellation; otherwise, <see langword="false"/>.</returns>
        public bool IsCancellation(CancellationToken cancellationToken)
        {
            return cancellationToken.IsCancellationRequested
                && !@this.IsCritical
                && IsAllCancellation(@this, depth: 0);

            static bool IsAllCancellation(Exception? current, int depth)
            {
                while (current is not null)
                {
                    if (depth >= MaxRecursionDepth)
                    {
                        return false;
                    }

                    if (current is OperationCanceledException)
                    {
                        return true;
                    }

                    if (current is AggregateException aggregate)
                    {
                        ReadOnlyCollection<Exception> innerExceptions = aggregate.InnerExceptions;
                        if (innerExceptions.Count == 0)
                        {
                            return false;
                        }

                        for (int i = 0; i < innerExceptions.Count; i++)
                        {
                            if (!IsAllCancellation(innerExceptions[i], depth + 1))
                            {
                                return false;
                            }
                        }

                        return true;
                    }

                    current = current.InnerException;
                    depth++;
                }

                return false;
            }
        }

        /// <summary>
        /// Classifies this exception into a recommended <see cref="LogLevel"/>.
        /// </summary>
        /// <param name="cancellationToken">An optional cancellation token used to distinguish caller cancellations from unexpected cancellations.</param>
        /// <returns>The recommended <see cref="LogLevel"/> for logging this exception.</returns>
        /// <remarks>
        /// Returns <see cref="LogLevel.Critical"/> for critical errors, <see cref="LogLevel.Debug"/> for <see cref="ExpectedException"/>, cooperative caller cancellations, and uncancellable <see cref="OperationCanceledException"/> instances, <see cref="LogLevel.Warning"/> for transient HTTP, socket, and timeout failures (including <see cref="OperationCanceledException"/> wrapping <see cref="TimeoutException"/>), and <see cref="LogLevel.Error"/> otherwise.
        /// For <see cref="AggregateException"/>, returns the highest severity among inner exceptions, capped at <see cref="LogLevel.Error"/>.
        /// </remarks>
        public LogLevel GetLogLevel(CancellationToken cancellationToken = default)
        {
            return @this.IsCritical
                ? LogLevel.Critical
                : Classify(@this, cancellationToken, depth: 0);

            static LogLevel Classify(
                Exception exception,
                CancellationToken cancellationToken,
                int depth
            )
            {
                if (depth >= MaxRecursionDepth)
                {
                    return LogLevel.Error;
                }

                if (exception is AggregateException aggregate)
                {
                    ReadOnlyCollection<Exception> innerExceptions = aggregate.InnerExceptions;
                    if (innerExceptions.Count == 0)
                    {
                        return LogLevel.Error;
                    }

                    LogLevel worstLevel = LogLevel.Debug;
                    for (int i = 0; i < innerExceptions.Count; i++)
                    {
                        LogLevel childLevel = Classify(
                            innerExceptions[i],
                            cancellationToken,
                            depth + 1
                        );
                        if (childLevel > worstLevel)
                        {
                            worstLevel = childLevel;
                            if (worstLevel >= LogLevel.Error)
                            {
                                return LogLevel.Error;
                            }
                        }
                    }

                    return worstLevel;
                }

                return exception switch
                {
                    ExpectedException => LogLevel.Debug,
                    _ when exception.IsCancellation(cancellationToken) => LogLevel.Debug,
                    OperationCanceledException when exception.IsOrContains<TimeoutException>() =>
                        LogLevel.Warning,
                    OperationCanceledException => cancellationToken.CanBeCanceled
                        ? LogLevel.Error
                        : LogLevel.Debug,
                    HttpRequestException
                    {
                        StatusCode: HttpStatusCode.RequestTimeout
                            or HttpStatusCode.TooManyRequests
                            or HttpStatusCode.InternalServerError
                            or HttpStatusCode.BadGateway
                            or HttpStatusCode.ServiceUnavailable
                            or HttpStatusCode.GatewayTimeout,
                    } => LogLevel.Warning,
                    HttpRequestException
                    {
                        StatusCode: null,
                        HttpRequestError: HttpRequestError.NameResolutionError
                            or HttpRequestError.ConnectionError
                            or HttpRequestError.ProxyTunnelError
                            or HttpRequestError.ResponseEnded,
                    } => LogLevel.Warning,
                    HttpRequestException { StatusCode: null }
                        when exception.IsOrContains<SocketException>()
                            || exception.IsOrContains<TimeoutException>() => LogLevel.Warning,
                    HttpRequestException => LogLevel.Error,
                    HttpIOException
                    {
                        HttpRequestError: HttpRequestError.ResponseEnded
                            or HttpRequestError.ConnectionError
                            or HttpRequestError.NameResolutionError
                            or HttpRequestError.ProxyTunnelError,
                    } => LogLevel.Warning,
                    HttpIOException
                        when exception.IsOrContains<SocketException>()
                            || exception.IsOrContains<TimeoutException>() => LogLevel.Warning,
                    HttpIOException => LogLevel.Error,
                    SocketException or TimeoutException => LogLevel.Warning,
                    IOException { InnerException: { } inner }
                        when Classify(inner, cancellationToken, depth + 1) is LogLevel.Warning =>
                        LogLevel.Warning,
                    _ => LogLevel.Error,
                };
            }
        }
    }
}
