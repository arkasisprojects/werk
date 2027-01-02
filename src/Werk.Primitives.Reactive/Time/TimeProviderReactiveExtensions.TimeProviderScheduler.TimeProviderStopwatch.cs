using System;
using System.Reactive.Concurrency;

namespace Werk.Primitives.Time;

public static partial class TimeProviderReactiveExtensions
{
    private sealed partial class TimeProviderScheduler
    {
        private sealed partial class TimeProviderStopwatch(TimeProvider timeProvider) : IStopwatch
        {
            private readonly long _startTimestamp = timeProvider.GetTimestamp();

            public TimeSpan Elapsed => timeProvider.GetElapsedTime(_startTimestamp);
        }
    }
}
