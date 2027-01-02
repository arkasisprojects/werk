using System;
using System.Collections.Generic;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Threading;

namespace Werk.Primitives.Time;

public static partial class TimeProviderReactiveExtensions
{
    private sealed partial class TimeProviderScheduler(TimeProvider timeProvider)
        : IScheduler,
            ISchedulerPeriodic,
            IStopwatchProvider,
            IServiceProvider
    {
        private static readonly TimeSpan _maxTimerDelay = TimeSpan.FromDays(49);

        [ThreadStatic]
        private static TimeProviderScheduler? _activeImmediateScheduler;

        [ThreadStatic]
        private static Queue<Action>? _immediateQueue;

        public DateTimeOffset Now => timeProvider.GetUtcNow();

        public IDisposable Schedule<TState>(
            TState state,
            Func<IScheduler, TState, IDisposable> action
        )
        {
            if (ReferenceEquals(_activeImmediateScheduler, this))
            {
                SingleAssignmentDisposable queuedDisposable = new();
                _immediateQueue ??= [];
                _immediateQueue.Enqueue(() =>
                {
                    if (!queuedDisposable.IsDisposed)
                    {
                        queuedDisposable.Disposable = action(this, state);
                    }
                });
                return queuedDisposable;
            }

            TimeProviderScheduler? previousScheduler = _activeImmediateScheduler;
            Queue<Action>? previousQueue = _immediateQueue;
            _activeImmediateScheduler = this;
            _immediateQueue = null;
            try
            {
                IDisposable scheduled = ScheduleTimer(state, TimeSpan.Zero, action);

                while (_immediateQueue is { Count: > 0 } queue)
                {
                    queue.Dequeue()();
                }

                return scheduled;
            }
            finally
            {
                _immediateQueue = previousQueue;
                _activeImmediateScheduler = previousScheduler;
            }
        }

        public IDisposable Schedule<TState>(
            TState state,
            TimeSpan dueTime,
            Func<IScheduler, TState, IDisposable> action
        )
        {
            return dueTime <= TimeSpan.Zero
                ? Schedule(state, action)
                : ScheduleTimer(state, dueTime, action);
        }

        public IDisposable Schedule<TState>(
            TState state,
            DateTimeOffset dueTime,
            Func<IScheduler, TState, IDisposable> action
        )
        {
            return Schedule(state, dueTime - Now, action);
        }

        public IDisposable SchedulePeriodic<TState>(
            TState state,
            TimeSpan period,
            Func<TState, TState> action
        )
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(period, TimeSpan.Zero);

            if (
                period == TimeSpan.Zero
                || (
                    ReferenceEquals(timeProvider, TimeProvider.System)
                    && period < TimeSpan.FromMilliseconds(1)
                )
            )
            {
                return ThreadPoolScheduler.Instance.SchedulePeriodic(state, TimeSpan.Zero, action);
            }

            if (period > _maxTimerDelay)
            {
                return Scheduler.Schedule(this, state, period, (s, recurse) =>
                    recurse(action(s), period)
                );
            }

            Lock gate = new();
            TState currentState = state;
            int disposed = 0;
            ITimer? timer = null;

            timer = timeProvider.CreateTimer(
                _ =>
                {
                    lock (gate)
                    {
                        if (Volatile.Read(ref disposed) != 0)
                        {
                            return;
                        }

                        bool succeeded = false;
                        try
                        {
                            currentState = action(currentState);
                            succeeded = true;
                        }
                        finally
                        {
                            if (!succeeded && Interlocked.Exchange(ref disposed, 1) == 0)
                            {
                                timer?.Dispose();
                            }
                        }
                    }
                },
                null,
                Timeout.InfiniteTimeSpan,
                Timeout.InfiniteTimeSpan
            );

            _ = timer.Change(period, period);

            return Disposable.Create(() =>
            {
                if (Interlocked.Exchange(ref disposed, 1) == 0)
                {
                    timer.Dispose();
                }
            });
        }

        public IStopwatch StartStopwatch()
        {
            return new TimeProviderStopwatch(timeProvider);
        }

        public object? GetService(Type serviceType)
        {
            return
                serviceType == typeof(IStopwatchProvider)
                || serviceType == typeof(ISchedulerPeriodic)
                ? this
                : null;
        }

        private SerialDisposable ScheduleTimer<TState>(
            TState state,
            TimeSpan dueTime,
            Func<IScheduler, TState, IDisposable> action
        )
        {
            SerialDisposable disposable = new();
            long startTimestamp = dueTime > _maxTimerDelay ? timeProvider.GetTimestamp() : 0;
            ITimer? timer = null;

            timer = timeProvider.CreateTimer(
                _ =>
                {
                    if (disposable.IsDisposed)
                    {
                        return;
                    }

                    if (dueTime > _maxTimerDelay)
                    {
                        TimeSpan remaining = dueTime - timeProvider.GetElapsedTime(startTimestamp);
                        if (remaining > TimeSpan.Zero)
                        {
                            _ = timer?.Change(
                                remaining > _maxTimerDelay ? _maxTimerDelay : remaining,
                                Timeout.InfiniteTimeSpan
                            );
                            return;
                        }
                    }

                    timer?.Dispose();

                    if (!disposable.IsDisposed)
                    {
                        disposable.Disposable = action(this, state);
                    }
                },
                null,
                Timeout.InfiniteTimeSpan,
                Timeout.InfiniteTimeSpan
            );

            disposable.Disposable = timer;

            if (!disposable.IsDisposed)
            {
                _ = timer.Change(
                    dueTime > _maxTimerDelay ? _maxTimerDelay : dueTime,
                    Timeout.InfiniteTimeSpan
                );
            }

            return disposable;
        }
    }
}
