using System;
using System.Reactive.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using Microsoft.Extensions.Logging;
using Werk.Primitives.Errors;
using Werk.Primitives.Functional;

namespace Werk.Primitives.UseCases;

/// <summary>
/// Provides a base class for reactive use cases providing timing logs, critical-exception propagation, and conversion of non-critical errors into failed <see cref="Result{T}"/> emissions.
/// </summary>
/// <param name="logger">The logger used for lifecycle and error diagnostics.</param>
/// <param name="timeProvider">The time source used to measure execution duration.</param>
public abstract partial class ObservableUseCase(ILogger logger, TimeProvider timeProvider)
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
    /// Executes <paramref name="execute"/> lazily on subscription, logging lifecycle events, rethrowing critical exceptions, and emitting non-critical exceptions as failed <see cref="Result{T}"/> values.
    /// </summary>
    /// <typeparam name="TState">The state tuple or value passed to <paramref name="execute"/> to avoid closure allocations.</typeparam>
    /// <typeparam name="TResult">The success payload type.</typeparam>
    /// <param name="state">The state forwarded to <paramref name="execute"/> on subscription.</param>
    /// <param name="execute">The factory returning the underlying observable sequence.</param>
    /// <returns>A cold observable sequence emitting <see cref="Result{T}"/> values with diagnostic logging and error boundaries.</returns>
    /// <remarks>
    /// Critical exceptions (<c>IsCritical == true</c>) emitted inside a <see cref="Result{T}"/> are rethrown via <see cref="ExceptionDispatchInfo.Throw(Exception)"/>.
    /// Critical exceptions arriving on the observable error channel propagate via <see cref="Observable.Throw{TResult}(Exception)"/> rather than being wrapped in a failed <see cref="Result{T}"/>.
    /// </remarks>
    protected IObservable<Result<TResult>> Run<TState, TResult>(
        TState state,
        Func<TState, IObservable<Result<TResult>>> execute
    )
    {
        return Observable.Defer(() =>
        {
            Logger.LogDebug("Use case {UseCaseName} execution started.", UseCaseName);
            long startTimestamp = TimeProvider.GetTimestamp();
            int terminated = 0;

            IObservable<Result<TResult>> source;
            try
            {
                source = execute(state);
            }
            catch (Exception ex) when (!ex.IsCritical)
            {
                LogUnhandledError(startTimestamp, ex);
                return Observable.Return<Result<TResult>>(ex);
            }

            return source
                .Do(
                    result =>
                    {
                        if (result is Exception error)
                        {
                            if (error.IsCritical)
                            {
                                ExceptionDispatchInfo.Throw(error);
                            }

                            double elapsedMs = Math.Round(
                                TimeProvider.GetElapsedTime(startTimestamp).TotalMilliseconds,
                                2
                            );
                            Logger.LogDebug(
                                "Use case {UseCaseName} emitted failure after {ElapsedMs} ms. ExceptionType: {ExceptionType}.",
                                UseCaseName,
                                elapsedMs,
                                error.GetType().Name
                            );
                        }
                    },
                    () =>
                    {
                        if (Interlocked.Exchange(ref terminated, 1) == 0)
                        {
                            TimeSpan elapsed = TimeProvider.GetElapsedTime(startTimestamp);
                            Logger.LogDebug(
                                "Use case {UseCaseName} completed in {ElapsedMs} ms.",
                                UseCaseName,
                                Math.Round(elapsed.TotalMilliseconds, 2)
                            );
                        }
                    }
                )
                .Catch(
                    (Exception ex) =>
                    {
                        _ = Interlocked.Exchange(ref terminated, 1);

                        if (ex.IsCritical)
                        {
                            return Observable.Throw<Result<TResult>>(ex);
                        }

                        LogUnhandledError(startTimestamp, ex);
                        return Observable.Return<Result<TResult>>(ex);
                    }
                )
                .Finally(() =>
                {
                    if (Interlocked.Exchange(ref terminated, 1) == 0)
                    {
                        TimeSpan elapsed = TimeProvider.GetElapsedTime(startTimestamp);
                        Logger.LogDebug(
                            "Use case {UseCaseName} stopped after {ElapsedMs} ms.",
                            UseCaseName,
                            Math.Round(elapsed.TotalMilliseconds, 2)
                        );
                    }
                });
        });
    }

    private void LogUnhandledError(long startTimestamp, Exception exception)
    {
        double elapsedMs = Math.Round(
            TimeProvider.GetElapsedTime(startTimestamp).TotalMilliseconds,
            2
        );
        if (exception is OperationCanceledException && !exception.IsOrContains<TimeoutException>())
        {
            Logger.LogDebug(
                "Use case {UseCaseName} canceled after {ElapsedMs} ms.",
                UseCaseName,
                elapsedMs
            );
            return;
        }

        Logger.Log(
            exception.GetLogLevel(),
            exception,
            "Use case {UseCaseName} failed after {ElapsedMs} ms.",
            UseCaseName,
            elapsedMs
        );
    }
}

/// <summary>
/// Provides a base class for parameterless reactive use cases returning <see cref="IObservable{T}"/> streams of <see cref="Result{T}"/>.
/// </summary>
/// <typeparam name="TResult">The success payload type.</typeparam>
/// <param name="logger">The logger used for lifecycle and error diagnostics.</param>
/// <param name="timeProvider">The time source used to measure execution duration.</param>
public abstract partial class ObservableUseCase<TResult>(ILogger logger, TimeProvider timeProvider)
    : ObservableUseCase(logger, timeProvider)
{
    /// <summary>
    /// Returns a cold observable that invokes <see cref="Execute"/> with diagnostic logging and error boundary handling on each subscription.
    /// </summary>
    /// <returns>A cold observable sequence emitting <see cref="Result{T}"/> values.</returns>
    public IObservable<Result<TResult>> Invoke()
    {
        return Run(this, static self => self.Execute());
    }

    /// <summary>
    /// Implements the use-case stream logic executed on subscription.
    /// </summary>
    /// <returns>An observable sequence emitting <see cref="Result{T}"/> values.</returns>
    protected abstract IObservable<Result<TResult>> Execute();
}

/// <summary>
/// Provides a base class for parameterized reactive use cases returning <see cref="IObservable{T}"/> streams of <see cref="Result{T}"/>.
/// </summary>
/// <typeparam name="TRequest">The input request type.</typeparam>
/// <typeparam name="TResult">The success payload type.</typeparam>
/// <param name="logger">The logger used for lifecycle and error diagnostics.</param>
/// <param name="timeProvider">The time source used to measure execution duration.</param>
public abstract partial class ObservableUseCase<TRequest, TResult>(
    ILogger logger,
    TimeProvider timeProvider
) : ObservableUseCase(logger, timeProvider)
{
    /// <summary>
    /// Returns a cold observable that invokes <see cref="Execute(TRequest)"/> with diagnostic logging and error boundary handling on each subscription.
    /// </summary>
    /// <param name="request">The input request passed to <see cref="Execute(TRequest)"/>.</param>
    /// <returns>A cold observable sequence emitting <see cref="Result{T}"/> values.</returns>
    public IObservable<Result<TResult>> Invoke(TRequest request)
    {
        return Run((Self: this, Request: request), static state =>
            state.Self.Execute(state.Request)
        );
    }

    /// <summary>
    /// Implements the use-case stream logic for the supplied <paramref name="request"/>.
    /// </summary>
    /// <param name="request">The input request for the operation.</param>
    /// <returns>An observable sequence emitting <see cref="Result{T}"/> values.</returns>
    protected abstract IObservable<Result<TResult>> Execute(TRequest request);
}
