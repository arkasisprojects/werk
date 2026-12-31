using System;

namespace Werk.Primitives.Functional;

public readonly partial struct Progress
{
    /// <summary>
    /// Represents determinate progress as a count of completed steps out of a positive total.
    /// </summary>
    public readonly partial record struct Steps
    {
        /// <summary>
        /// Initializes a new <see cref="Steps"/> value verifying <c>total &gt; 0</c> and <c>0 &lt;= current &lt;= total</c>.
        /// </summary>
        /// <param name="current">The number of completed steps (must be non-negative and at most <paramref name="total"/>).</param>
        /// <param name="total">The total number of steps (must be greater than zero).</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="total"/> is not positive, <paramref name="current"/> is negative, or <paramref name="current"/> exceeds <paramref name="total"/>.</exception>
        public Steps(long current, long total)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(total);
            ArgumentOutOfRangeException.ThrowIfNegative(current);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(current, total);

            Current = current;
            Total = total;
        }

        /// <summary>
        /// Gets the number of completed steps.
        /// </summary>
        public long Current { get; }

        /// <summary>
        /// Gets the total number of steps.
        /// </summary>
        public long Total { get; }

        /// <summary>
        /// Gets the completion fraction clamped to <c>[0.0, 1.0]</c>, or <c>0.0</c> for an uninitialized instance.
        /// </summary>
        public double Fraction => Total > 0 ? Math.Clamp((double)Current / Total, 0.0, 1.0) : 0.0;

        /// <summary>
        /// Gets the completion percentage clamped to <c>[0.0, 100.0]</c>, or <c>0.0</c> for an uninitialized instance.
        /// </summary>
        public double Percentage =>
            Total > 0 ? Math.Clamp((double)Current / Total * 100.0, 0.0, 100.0) : 0.0;

        /// <inheritdoc />
        public override string ToString()
        {
            return FormattableString.Invariant($"{Current} / {Total} ({Percentage:0.##}%)");
        }
    }
}
