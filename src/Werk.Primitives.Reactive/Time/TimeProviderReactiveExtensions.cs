using System;
using System.Reactive.Concurrency;
using System.Runtime.CompilerServices;

namespace Werk.Primitives.Time;

/// <summary>
/// Provides <c>System.Reactive</c> scheduling extensions for <see cref="TimeProvider"/>.
/// </summary>
public static partial class TimeProviderReactiveExtensions
{
    private static readonly ConditionalWeakTable<TimeProvider, IScheduler> _schedulerCache = [];

    extension(TimeProvider @this)
    {
        /// <summary>
        /// Returns a cached <see cref="IScheduler"/> backed by this <see cref="TimeProvider"/> (supporting periodic scheduling and stopwatches).
        /// </summary>
        /// <returns>The cached <see cref="IScheduler"/> instance associated with this <see cref="TimeProvider"/>.</returns>
        /// <remarks>
        /// Instances are cached weakly via <see cref="ConditionalWeakTable{TKey, TValue}"/> so transient <see cref="TimeProvider"/> instances can still be garbage collected.
        /// Delays longer than 49 days are automatically chained into multiple timer intervals.
        /// Periodic schedules with <see cref="TimeSpan.Zero"/> (or intervals under 1 ms on <see cref="TimeProvider.System"/>) delegate to <see cref="ThreadPoolScheduler.Instance"/>.
        /// </remarks>
        public IScheduler ToScheduler()
        {
            return _schedulerCache.GetValue(@this, static provider => new TimeProviderScheduler(
                provider
            ));
        }
    }
}
