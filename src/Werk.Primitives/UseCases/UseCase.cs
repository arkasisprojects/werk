using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Werk.Primitives.Errors;
using Werk.Primitives.Functional;

namespace Werk.Primitives.UseCases;

/// <summary>
/// Provides a base class for asynchronous use cases providing timing logs, critical-exception propagation, and conversion of non-critical errors into failed <see cref="Result{T}"/> values.
/// </summary>
/// <param name="logger">The logger used for lifecycle and error diagnostics.</param>
/// <param name="timeProvider">The time source used to measure execution duration.</param>
public abstract partial class UseCase(ILogger logger, TimeProvider timeProvider)
{
    /// <summary>
    /// Gets the logger used for use-case diagnostics.
    /// </summary>
    protected ILogger Logger { get; } = logger;

    /// <summary>
    /// Gets the time provider used to measure elapsed execution time.
    /// </summary>
    protected TimeProvider TimeProvider { get; } = timeProvider;

    /// <summary>
    /// Gets the cached runtime type name of this use case for structured log output.
    /// </summary>
    protected string UseCaseName => field ??= GetType().Name;

    /// <summary>
    /// Executes <paramref name="execute"/> with lifecycle logging, critical-exception propagation, and conversion of non-critical exceptions into failed <see cref="Result{T}"/> values.
    /// </summary>
    /// <typeparam name="TState">The state tuple or value passed to <paramref name="execute"/> to avoid closure allocations.</typeparam>
    /// <typeparam name="TResult">The success payload type.</typeparam>
    /// <param name="state">The state forwarded to <paramref name="execute"/>.</param>
    /// <param name="execute">The asynchronous operation returning a <see cref="Result{T}"/>.</param>
    /// <param name="cancellationToken">A token to cancel execution.</param>
    /// <returns>A task producing the operation's <see cref="Result{T}"/> (or a failed result containing <see cref="OperationCanceledException"/> when pre-canceled).</returns>
    /// <remarks>
    /// If <paramref name="execute"/> returns a failed <see cref="Result{T}"/> containing a critical exception (<c>IsCritical == true</c>), it is rethrown via <see cref="ExceptionDispatchInfo.Throw(Exception)"/> instead of being returned as a failed result.
    /// </remarks>
    protected async Task<Result<TResult>> RunAsync<TState, TResult>(
        TState state,
        Func<TState, CancellationToken, Task<Result<TResult>>> execute,
        CancellationToken cancellationToken = default
    )
    {
        if (cancellationToken.IsCancellationRequested)
        {
            Logger.LogDebug(
                "Use case {UseCaseName} canceled before execution started.",
                UseCaseName
            );
            return new OperationCanceledException(cancellationToken);
        }

        Logger.LogDebug("Use case {UseCaseName} execution started.", UseCaseName);
        long startTimestamp = TimeProvider.GetTimestamp();

        try
        {
            Result<TResult> result = await execute(state, cancellationToken);
            TimeSpan elapsed = TimeProvider.GetElapsedTime(startTimestamp);

            if (result is Exception error)
            {
                if (error.IsCritical)
                {
                    ExceptionDispatchInfo.Throw(error);
                }

                LogFailure(elapsed, error, cancellationToken);
            }
            else
            {
                Logger.LogDebug(
                    "Use case {UseCaseName} completed in {ElapsedMs} ms.",
                    UseCaseName,
                    Math.Round(elapsed.TotalMilliseconds, 2)
                );
            }

            return result;
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            double elapsedMs = Math.Round(
                TimeProvider.GetElapsedTime(startTimestamp).TotalMilliseconds,
                2
            );
            if (ex.IsCancellation(cancellationToken))
            {
                Logger.LogDebug(
                    "Use case {UseCaseName} canceled after {ElapsedMs} ms.",
                    UseCaseName,
                    elapsedMs
                );
            }
            else
            {
                Logger.Log(
                    ex.GetLogLevel(cancellationToken),
                    ex,
                    "Use case {UseCaseName} failed after {ElapsedMs} ms.",
                    UseCaseName,
                    elapsedMs
                );
            }

            return ex;
        }
    }

    private void LogFailure(
        TimeSpan elapsed,
        Exception error,
        CancellationToken cancellationToken = default
    )
    {
        double elapsedMs = Math.Round(elapsed.TotalMilliseconds, 2);
        if (error.IsCancellation(cancellationToken))
        {
            Logger.LogDebug(
                "Use case {UseCaseName} canceled after {ElapsedMs} ms.",
                UseCaseName,
                elapsedMs
            );
        }
        else
        {
            Logger.LogDebug(
                "Use case {UseCaseName} returned failure after {ElapsedMs} ms. ExceptionType: {ExceptionType}.",
                UseCaseName,
                elapsedMs,
                error.GetType().Name
            );
        }
    }
}

/// <summary>
/// Provides a base class for parameterless asynchronous use cases returning <see cref="Result{T}"/>.
/// </summary>
/// <typeparam name="TResult">The success payload type.</typeparam>
/// <param name="logger">The logger used for lifecycle and error diagnostics.</param>
/// <param name="timeProvider">The time source used to measure execution duration.</param>
public abstract partial class UseCase<TResult>(ILogger logger, TimeProvider timeProvider)
    : UseCase(logger, timeProvider)
{
    /// <summary>
    /// Invokes <see cref="ExecuteAsync"/> with diagnostic logging and error boundary handling.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel execution.</param>
    /// <returns>A task producing the <see cref="Result{T}"/> of the operation.</returns>
    public Task<Result<TResult>> InvokeAsync(CancellationToken cancellationToken = default)
    {
        return RunAsync(this, static (self, ct) => self.ExecuteAsync(ct), cancellationToken);
    }

    /// <summary>
    /// Implements the asynchronous use-case logic.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel execution.</param>
    /// <returns>A task producing the <see cref="Result{T}"/> of the operation.</returns>
    protected abstract Task<Result<TResult>> ExecuteAsync(
        CancellationToken cancellationToken = default
    );
}

/// <summary>
/// Provides a base class for parameterized asynchronous use cases returning <see cref="Result{T}"/>.
/// </summary>
/// <typeparam name="TRequest">The input request type.</typeparam>
/// <typeparam name="TResult">The success payload type.</typeparam>
/// <param name="logger">The logger used for lifecycle and error diagnostics.</param>
/// <param name="timeProvider">The time source used to measure execution duration.</param>
public abstract partial class UseCase<TRequest, TResult>(ILogger logger, TimeProvider timeProvider)
    : UseCase(logger, timeProvider)
{
    /// <summary>
    /// Invokes <see cref="ExecuteAsync(TRequest, CancellationToken)"/> with diagnostic logging and error boundary handling.
    /// </summary>
    /// <param name="request">The input request passed to <see cref="ExecuteAsync(TRequest, CancellationToken)"/>.</param>
    /// <param name="cancellationToken">A token to cancel execution.</param>
    /// <returns>A task producing the <see cref="Result{T}"/> of the operation.</returns>
    public Task<Result<TResult>> InvokeAsync(
        TRequest request,
        CancellationToken cancellationToken = default
    )
    {
        return RunAsync(
            (Self: this, Request: request),
            static (state, ct) => state.Self.ExecuteAsync(state.Request, ct),
            cancellationToken
        );
    }

    /// <summary>
    /// Implements the asynchronous use-case logic for the supplied <paramref name="request"/>.
    /// </summary>
    /// <param name="request">The input request for the operation.</param>
    /// <param name="cancellationToken">A token to cancel execution.</param>
    /// <returns>A task producing the <see cref="Result{T}"/> of the operation.</returns>
    protected abstract Task<Result<TResult>> ExecuteAsync(
        TRequest request,
        CancellationToken cancellationToken = default
    );
}
