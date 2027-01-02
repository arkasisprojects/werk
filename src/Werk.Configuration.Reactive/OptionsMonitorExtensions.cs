using System;
using System.Collections.Generic;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Werk.Primitives.Errors;
using Werk.Primitives.Functional;

namespace Werk.Configuration;

/// <summary>
/// Provides <c>System.Reactive</c> extensions for observing <see cref="IOptionsMonitor{TOptions}"/> changes safely.
/// </summary>
public static partial class OptionsMonitorExtensions
{
    extension<TConfig>(IOptionsMonitor<TConfig> @this)
    {
        /// <summary>
        /// Observes initial and reloaded values of a named or default option as a synchronized, deduplicated stream of <see cref="Result{T}"/> instances.
        /// </summary>
        /// <param name="logger">An optional logger used to record configuration loads, updates, and resolution failures.</param>
        /// <param name="name">The named options key to observe, or <see langword="null"/> for <see cref="Options.DefaultName"/>.</param>
        /// <param name="comparer">An optional equality comparer used to deduplicate consecutive <typeparamref name="TConfig"/> values.</param>
        /// <returns>An observable sequence emitting resolved <typeparamref name="TConfig"/> values or non-critical exceptions thrown during initial resolution.</returns>
        /// <remarks>
        /// The returned observable is cold: each subscription registers its own <see cref="IOptionsMonitor{TOptions}.OnChange"/> callback. Use operators such as <c>Replay(1).RefCount()</c> to share a single subscription.
        /// Values pushed by <see cref="IOptionsMonitor{TOptions}.OnChange"/> are emitted directly without re-invoking <see cref="IOptionsMonitor{TOptions}.Get"/>, preserving monotonic ordering if a change fires during initial subscription.
        /// Emissions run synchronously on the underlying change-token callback thread; apply <c>ObserveOn</c> when off-thread execution or subscriber isolation is required.
        /// Consecutive equal results are suppressed via <see cref="Observable.DistinctUntilChanged{TSource}(IObservable{TSource})"/>. Non-record option classes require value equality overrides or an explicit <paramref name="comparer"/> for deduplication.
        /// Critical exceptions (<c>IsCritical == true</c>) are not caught into <see cref="Result{T}"/>. Standard <see cref="OptionsMonitor{TOptions}"/> resolves options before invoking <see cref="IOptionsMonitor{TOptions}.OnChange"/>, so reload-time factory failures are captured only on initial subscription unless a custom monitor invokes <see cref="IOptionsMonitor{TOptions}.OnChange"/> or throws differently.
        /// </remarks>
        public IObservable<Result<TConfig>> ObserveWithHotReload(
            ILogger? logger = null,
            string? name = null,
            IEqualityComparer<TConfig>? comparer = null
        )
        {
            string targetName = name ?? Options.DefaultName;
            string configTypeName = FormatTypeName(typeof(TConfig));
            string optionNameLabel = string.IsNullOrEmpty(targetName) ? "Default" : targetName;

            return Observable.Defer(() =>
            {
                bool isInitial = true;

                IObservable<Result<TConfig>> source = Observable.Create<Result<TConfig>>(observer =>
                {
                    Lock gate = new();
                    bool hasReceivedChange = false;
                    bool disposed = false;

                    IDisposable reloadSubscription = RegisterReload(
                        @this,
                        targetName,
                        updatedValue =>
                        {
                            lock (gate)
                            {
                                if (disposed)
                                {
                                    return;
                                }

                                hasReceivedChange = true;
                                observer.OnNext(new Result<TConfig>(updatedValue));
                            }
                        }
                    );

                    lock (gate)
                    {
                        if (!disposed && !hasReceivedChange)
                        {
                            Result<TConfig> initialResult;
                            try
                            {
                                initialResult = new(@this.Get(targetName));
                            }
                            catch (Exception ex) when (!ex.IsCritical)
                            {
                                logger?.Log(
                                    ex.GetLogLevel(),
                                    ex,
                                    "Failed to resolve configuration. ConfigType: {ConfigType}, OptionName: {OptionName}.",
                                    configTypeName,
                                    optionNameLabel
                                );
                                initialResult = ex;
                            }

                            observer.OnNext(initialResult);
                        }
                    }

                    return Disposable.Create(() =>
                    {
                        lock (gate)
                        {
                            disposed = true;
                        }

                        reloadSubscription.Dispose();
                    });
                });

                IObservable<Result<TConfig>> distinct = comparer is not null
                    ? source.DistinctUntilChanged(new ResultEqualityComparer<TConfig>(comparer))
                    : source.DistinctUntilChanged();

                return distinct.Do(result =>
                {
                    bool wasInitial = isInitial;
                    isInitial = false;

                    if (result is Exception)
                    {
                        return;
                    }

                    if (wasInitial)
                    {
                        logger?.LogDebug(
                            "Configuration loaded. ConfigType: {ConfigType}, OptionName: {OptionName}.",
                            configTypeName,
                            optionNameLabel
                        );
                    }
                    else
                    {
                        logger?.LogDebug(
                            "Configuration updated. ConfigType: {ConfigType}, OptionName: {OptionName}.",
                            configTypeName,
                            optionNameLabel
                        );
                    }
                });
            });
        }
    }

    private static IDisposable RegisterReload<TConfig>(
        IOptionsMonitor<TConfig> optionsMonitor,
        string targetName,
        Action<TConfig> onReload
    )
    {
        return optionsMonitor.OnChange(
            (value, changedName) =>
            {
                if (
                    string.Equals(
                        changedName ?? Options.DefaultName,
                        targetName,
                        StringComparison.Ordinal
                    )
                )
                {
                    onReload(value);
                }
            }
        ) ?? Disposable.Empty;
    }

    private static string FormatTypeName(Type type)
    {
        if (!type.IsGenericType)
        {
            return type.Name;
        }

        int tickIndex = type.Name.IndexOf('`');
        string baseName = tickIndex >= 0 ? type.Name[..tickIndex] : type.Name;
        string[] arguments = Array.ConvertAll(type.GetGenericArguments(), FormatTypeName);
        return $"{baseName}<{string.Join(", ", arguments)}>";
    }
}
