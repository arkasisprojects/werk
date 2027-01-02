using System;
using System.Reactive.Linq;
using Werk.Primitives.Errors;

namespace Werk.Primitives.Functional;

/// <summary>
/// Provides <c>System.Reactive</c> extensions for capturing non-critical failures into <see cref="Result{T}"/> streams.
/// </summary>
public static partial class ObservableResultExtensions
{
    extension<T>(IObservable<T> @this)
    {
        /// <summary>
        /// Projects each element into a successful <see cref="Result{T}"/> and captures non-critical errors as failed <see cref="Result{T}"/> values.
        /// </summary>
        /// <param name="onError">Optional callback invoked when a non-critical exception is captured before emitting the failed result.</param>
        /// <returns>An observable sequence emitting <see cref="Result{T}"/> values.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="this"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Critical exceptions (where <c>IsCritical</c> from <see cref="ExceptionExtensions"/> is <see langword="true"/>) propagate on the <c>OnError</c> channel without invoking <paramref name="onError"/>.
        /// Capturing a non-critical exception emits the failed <see cref="Result{T}"/> and completes the sequence.
        /// </remarks>
        public IObservable<Result<T>> AsResult(Action<Exception>? onError = null)
        {
            ArgumentNullException.ThrowIfNull(@this);
            return @this.Select(static value => new Result<T>(value)).CatchNonCritical(onError);
        }
    }

    extension<T>(IObservable<Result<T>> @this)
    {
        /// <summary>
        /// Captures non-critical exceptions from the sequence and emits them as failed <see cref="Result{T}"/> values.
        /// </summary>
        /// <param name="onError">Optional callback invoked when a non-critical exception is captured before emitting the failed result.</param>
        /// <returns>An observable sequence that emits captured non-critical exceptions as failed <see cref="Result{T}"/> values and completes.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="this"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Critical exceptions (where <c>IsCritical</c> from <see cref="ExceptionExtensions"/> is <see langword="true"/>) propagate on the <c>OnError</c> channel without invoking <paramref name="onError"/>.
        /// Existing successful and failed <see cref="Result{T}"/> emissions pass through unchanged.
        /// </remarks>
        public IObservable<Result<T>> CatchNonCritical(Action<Exception>? onError = null)
        {
            ArgumentNullException.ThrowIfNull(@this);
            return @this.Catch(
                (Exception ex) =>
                {
                    if (ex.IsCritical)
                    {
                        return Observable.Throw<Result<T>>(ex);
                    }

                    onError?.Invoke(ex);
                    return Observable.Return<Result<T>>(ex);
                }
            );
        }
    }
}
