using System;

namespace Werk.Primitives.Time;

/// <summary>
/// Provides <see cref="DateOnly"/> and <see cref="TimeOnly"/> convenience helpers for <see cref="TimeProvider"/>.
/// </summary>
public static partial class TimeProviderExtensions
{
    extension(TimeProvider @this)
    {
        /// <summary>
        /// Gets the current local date from this <see cref="TimeProvider"/>.
        /// </summary>
        /// <returns>The local <see cref="DateOnly"/> component of <see cref="TimeProvider.GetLocalNow()"/>.</returns>
        public DateOnly GetLocalDate()
        {
            return DateOnly.FromDateTime(@this.GetLocalNow().DateTime);
        }

        /// <summary>
        /// Gets the current local time of day from this <see cref="TimeProvider"/>.
        /// </summary>
        /// <returns>The local <see cref="TimeOnly"/> component of <see cref="TimeProvider.GetLocalNow()"/>.</returns>
        public TimeOnly GetLocalTime()
        {
            return TimeOnly.FromDateTime(@this.GetLocalNow().DateTime);
        }

        /// <summary>
        /// Gets the current UTC date from this <see cref="TimeProvider"/>.
        /// </summary>
        /// <returns>The UTC <see cref="DateOnly"/> component of <see cref="TimeProvider.GetUtcNow()"/>.</returns>
        public DateOnly GetUtcDate()
        {
            return DateOnly.FromDateTime(@this.GetUtcNow().UtcDateTime);
        }

        /// <summary>
        /// Gets the current UTC time of day from this <see cref="TimeProvider"/>.
        /// </summary>
        /// <returns>The UTC <see cref="TimeOnly"/> component of <see cref="TimeProvider.GetUtcNow()"/>.</returns>
        public TimeOnly GetUtcTime()
        {
            return TimeOnly.FromDateTime(@this.GetUtcNow().UtcDateTime);
        }
    }
}
